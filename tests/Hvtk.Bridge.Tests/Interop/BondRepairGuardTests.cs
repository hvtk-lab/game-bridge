using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class BondRepairGuardTests
{
    private static readonly HeroPair Pair = new("a", "b");

    private static int? MapCode(RelationLevel level) =>
        NativeRelationCodes.TryToFriendshipCode(level, out var code) ? code : null;

    [Fact]
    public void T06_StopsBeforeWritingLevelsWhenPlayerSpouseOrSharedChildProtectsPair()
    {
        var wroteLevel = false;
        var removed = false;
        BondRepairVerifier.Operations BaseOps(bool isSpouse = false, bool? hasChild = false) => new(
            IsActiveSpouse: () => isSpouse,
            IsProtectedChildState: () => hasChild,
            HasBondFirstToSecond: () => true,
            HasBondSecondToFirst: () => true,
            RemoveFirstToSecond: () => { removed = true; return true; },
            RemoveSecondToFirst: () => { removed = true; return true; },
            WriteLevelFirstToSecond: _ => { wroteLevel = true; return true; },
            WriteLevelSecondToFirst: _ => { wroteLevel = true; return true; },
            ReadLevelFirstToSecond: () => 4,
            ReadLevelSecondToFirst: () => 3,
            ProtectedRolesIntact: () => true);

        // Player exempt.
        var playerRes = BondRepairVerifier.Execute("c1", Pair, "a", BondType.SWORN_BOND, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode, BaseOps());
        Assert.Equal(BondRepairStatus.SKIPPED_PROTECTED, playerRes.Status);
        Assert.False(removed);
        Assert.False(wroteLevel);

        // Active spouse blocks removal AND level writes.
        var spouseRes = BondRepairVerifier.Execute("c2", Pair, "player", BondType.LOVER, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode, BaseOps(isSpouse: true));
        Assert.Equal(BondRepairStatus.SKIPPED_PROTECTED, spouseRes.Status);
        Assert.False(removed);
        Assert.False(wroteLevel);

        // Shared child blocks romance removal AND level writes.
        var childRes = BondRepairVerifier.Execute("c3", Pair, "player", BondType.BELOVED, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode, BaseOps(hasChild: true));
        Assert.Equal(BondRepairStatus.SKIPPED_PROTECTED, childRes.Status);
        Assert.False(removed);
        Assert.False(wroteLevel);

        // Unknown child evidence returns INCOMPLETE (no write).
        var unknownChild = BondRepairVerifier.Execute("c4", Pair, "player", BondType.LOVER, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode, BaseOps(hasChild: null));
        Assert.Equal(BondRepairStatus.INCOMPLETE, unknownChild.Status);
        Assert.False(removed);
        Assert.False(wroteLevel);

        // Legacy SPOUSE command always skipped.
        var legacySpouse = BondRepairVerifier.Execute("c5", Pair, "player", BondType.SPOUSE, null, null, MapCode, BaseOps());
        Assert.Equal(BondRepairStatus.SKIPPED_PROTECTED, legacySpouse.Status);
    }

    [Fact]
    public void T15_ReverseChildLinksAndIncompleteRosterPreventRemoval()
    {
        var roster = new List<(string Id, string? Father, string? Mother)> { ("a", null, null), ("b", null, null) };
        var empty = new HashSet<string>();
        Assert.False(BondRepairVerifier.SharedChild(Pair, empty, empty, roster));
        Assert.Null(BondRepairVerifier.SharedChild(Pair, new HashSet<string> { "missing" }, empty, roster));
        roster.Add(("off-roster", "a", "b"));
        Assert.True(BondRepairVerifier.SharedChild(Pair, empty, empty, roster));
        roster[2] = ("off-roster", "a", "third");
        Assert.Null(BondRepairVerifier.SharedChild(Pair, empty, empty, roster));
        Assert.False(BondRepairVerifier.SharedChild(Pair, new HashSet<string> { "off-roster" }, empty, roster));
    }

    [Fact]
    public void T10_ConcurrentRomanceOnlyPermitsIsolatedOathRemoval()
    {
        var both = new[] { BondType.LOVER, BondType.SWORN_BOND };
        Assert.Null(BondRepairVerifier.CheckRoles(BondType.SWORN_BOND, both, false));
        Assert.Equal(BondRepairStatus.SUPERSEDED, BondRepairVerifier.CheckRoles(BondType.SWORN_BOND, both, true));
        Assert.Equal(BondRepairStatus.SUPERSEDED, BondRepairVerifier.CheckRoles(BondType.BELOVED, new[] { BondType.LOVER }, false));
        Assert.Equal(BondRepairStatus.SKIPPED_PROTECTED, BondRepairVerifier.CheckRoles(BondType.LOVER, new[] { BondType.SPOUSE }, false));
    }

    [Fact]
    public void T08_RepairSurvivesNextDayCaptureButExpiresOnReload()
    {
        var date = new GameDate(190, 3, 15);
        var request = new SessionSyncRequest(new CampaignRef("p", "S10102", "P", 155),
            date, new HeroRef("p", "P"), 1);
        var world = new WorldSession(request);
        var command = new RevokeRelation("pending", Pair, BondType.SWORN_BOND,
            RepairSnapshotId: world.RepairSnapshotId);
        var tomorrow = date with { Day = 16 };
        world.ObserveDate(tomorrow);
        Assert.Null(BondRepairVerifier.CheckCapture(command, world.RepairSnapshotId));
        Assert.True(world.Enqueue(new DayTick(tomorrow, Array.Empty<HeroSnapshot>(),
            RepairSnapshotId: world.RepairSnapshotId)));
        var tick = Assert.IsType<DayTick>(Assert.Single(world.DrainEvents()));
        Assert.Null(BondRepairVerifier.CheckCapture(command, tick.RepairSnapshotId));
        var reloaded = new WorldSession(request);
        Assert.Equal(BondRepairStatus.SUPERSEDED,
            BondRepairVerifier.CheckCapture(command, reloaded.RepairSnapshotId)!.Status);
    }

    [Fact]
    public void T08_ExpiredCaptureCannotTouchANewerOath()
    {
        var command = new RevokeRelation("old", Pair, BondType.SWORN_BOND, RepairSnapshotId: "snapshot1");
        Assert.Null(BondRepairVerifier.CheckCapture(command, "snapshot1"));
        Assert.Equal(BondRepairStatus.SUPERSEDED, BondRepairVerifier.CheckCapture(command, "snapshot2")!.Status);
        Assert.Equal(BondRepairStatus.SUPERSEDED, BondRepairVerifier.CheckCapture(command, null)!.Status);
        Assert.Equal(BondRepairStatus.SUPERSEDED,
            BondRepairVerifier.CheckCapture(command with { RepairSnapshotId = null }, null)!.Status);
    }

    [Fact]
    public void T08_OnlyProvenPartialRemovalCanResumeLevelWrites()
    {
        var progress = new BondRepairVerifier.Progress();
        var present = false;
        var fail = true;
        int first = 5, second = 5, writes = 0;
        BondRepairStatus Apply() => BondRepairVerifier.Execute("old", Pair, "player", BondType.SWORN_BOND,
            RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode,
            new BondRepairVerifier.Operations(
                () => false, () => false, () => present, () => present,
                () => { present = false; return true; }, () => true,
                code => { first = code; writes++; return true; },
                code => { if (fail) return false; second = code; writes++; return true; },
                () => first, () => second, () => true), progress).Status;
        Assert.Equal(BondRepairStatus.SUPERSEDED, Apply());
        Assert.Equal((5, 5, 0), (first, second, writes));
        present = true;
        Assert.Equal(BondRepairStatus.INCOMPLETE, Apply());
        Assert.Equal((4, 5, 1), (first, second, writes));
        fail = false;
        Assert.Equal(BondRepairStatus.APPLIED, Apply());
        Assert.Equal((4, 3, 2), (first, second, writes));
        Assert.Equal(BondRepairStatus.ALREADY_APPLIED, Apply());
        present = true;
        Assert.Equal(BondRepairStatus.SUPERSEDED, Apply());
        Assert.True(present);
        Assert.Equal(2, writes);
    }

    [Fact]
    public void T07_ReportsIncompleteOnOneSidedFailureOrFailedReadback()
    {
        var bondA = true;
        var bondB = true;
        int? lvlA = null;
        int? lvlB = null;

        // Second direction remove fails -> INCOMPLETE, no level written.
        var partialRemove = BondRepairVerifier.Execute(
            "c1", Pair, "player", BondType.SWORN_BOND, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode,
            new BondRepairVerifier.Operations(
                () => false, () => false,
                () => bondA, () => bondB,
                () => { bondA = false; return true; },
                () => false,
                c => { lvlA = c; return true; },
                c => { lvlB = c; return true; },
                () => lvlA, () => lvlB,
                () => true));
        Assert.Equal(BondRepairStatus.INCOMPLETE, partialRemove.Status);
        Assert.Null(lvlA);
        Assert.Null(lvlB);

        // Retry finishes remaining side + writes & verifies levels -> APPLIED.
        var retry = BondRepairVerifier.Execute(
            "c1", Pair, "player", BondType.SWORN_BOND, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode,
            new BondRepairVerifier.Operations(
                () => false, () => false,
                () => bondA, () => bondB,
                () => { bondA = false; return true; },
                () => { bondB = false; return true; },
                c => { lvlA = c; return true; },
                c => { lvlB = c; return true; },
                () => lvlA, () => lvlB,
                () => true));
        Assert.Equal(BondRepairStatus.APPLIED, retry.Status);
        Assert.Equal(4, lvlA);
        Assert.Equal(3, lvlB);

        // T08: Re-delivering the same command when already clean -> ALREADY_APPLIED idempotently.
        var dup = BondRepairVerifier.Execute(
            "c1", Pair, "player", BondType.SWORN_BOND, RelationLevel.BEST_FRIEND, RelationLevel.GOOD_FRIEND, MapCode,
            new BondRepairVerifier.Operations(
                () => false, () => false,
                () => bondA, () => bondB,
                () => throw new InvalidOperationException("must not re-remove"),
                () => throw new InvalidOperationException("must not re-remove"),
                _ => throw new InvalidOperationException("must not rewrite level"),
                _ => throw new InvalidOperationException("must not rewrite level"),
                () => lvlA, () => lvlB,
                () => true));
        Assert.Equal(BondRepairStatus.ALREADY_APPLIED, dup.Status);
    }

    [Fact]
    public void R2_3_CheckSnapshotRolesDefersUnclassifiedRomanceAndProtectsLevels()
    {
        var emptySworn = Array.Empty<string>();
        var emptyRomance = new Dictionary<string, BondType>();
        var emptySpouse = Array.Empty<string>();

        var uA = new NativeBondSnapshot(emptySworn, emptyRomance, emptySpouse, UnclassifiedRomance: new[] { "npc_b" });
        var uB = new NativeBondSnapshot(emptySworn, emptyRomance, emptySpouse, UnclassifiedRomance: new[] { "npc_a" });

        // Romantic repair when only UnclassifiedRomance is observed -> retryable INCOMPLETE (never APPLIED/ALREADY_APPLIED).
        Assert.Equal(
            BondRepairStatus.INCOMPLETE,
            BondRepairVerifier.CheckSnapshotRoles(BondType.BELOVED, uA, uB, "npc_a", "npc_b", writesLevels: false));
        Assert.Equal(
            BondRepairStatus.INCOMPLETE,
            BondRepairVerifier.CheckSnapshotRoles(BondType.LOVER, uA, uB, "npc_a", "npc_b", writesLevels: true));

        // SWORN_BOND repair writing friendship levels alongside UnclassifiedRomance -> SUPERSEDED (never overwrite romance levels).
        var swornPlusUA = new NativeBondSnapshot(new[] { "npc_b" }, emptyRomance, emptySpouse, UnclassifiedRomance: new[] { "npc_b" });
        var swornPlusUB = new NativeBondSnapshot(new[] { "npc_a" }, emptyRomance, emptySpouse, UnclassifiedRomance: new[] { "npc_a" });
        Assert.Equal(
            BondRepairStatus.SUPERSEDED,
            BondRepairVerifier.CheckSnapshotRoles(BondType.SWORN_BOND, swornPlusUA, swornPlusUB, "npc_a", "npc_b", writesLevels: true));

        // SWORN_BOND repair without level writes alongside UnclassifiedRomance is permitted independently.
        Assert.Null(
            BondRepairVerifier.CheckSnapshotRoles(BondType.SWORN_BOND, swornPlusUA, swornPlusUB, "npc_a", "npc_b", writesLevels: false));

        // Active SPOUSE always returns SKIPPED_PROTECTED.
        var spouseA = new NativeBondSnapshot(emptySworn, emptyRomance, new[] { "npc_b" });
        Assert.Equal(
            BondRepairStatus.SKIPPED_PROTECTED,
            BondRepairVerifier.CheckSnapshotRoles(BondType.BELOVED, spouseA, uB, "npc_a", "npc_b", writesLevels: false));
    }

    [Fact]
    public void M2_F1_R2_IdentityFenceStopsWithZeroWritesOnChangeUnavailableConflictOrDeceased()
    {
        const string sessionId = "sess-f1";
        var initialMap = new NativeHeroIdentitySnapshot(new Dictionary<string, string> { ["WJ10112"] = "WJ9" });
        var activeNormal = new HashSet<string>(StringComparer.Ordinal) { "WJ10001", "WJ10104", "WJ9" };
        var enqueuedToken = HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, initialMap, activeNormal);
        var pair = new HeroPair("WJ10104", "WJ9");
        var cmd = new RevokeRelation("cmd-f1", pair, BondType.SWORN_BOND, RepairSnapshotId: enqueuedToken);

        int nativeWrites = 0;
        BondRepairResult RunGuarded(
            string? liveToken,
            NativeHeroIdentitySnapshot? liveIdentities,
            IReadOnlySet<string>? liveActive,
            IReadOnlySet<string>? liveDeceased = null)
        {
            var fenced = BondRepairVerifier.CheckIdentityFence(cmd, liveToken, liveIdentities, liveActive, liveDeceased);
            if (fenced != null) return fenced;
            return BondRepairVerifier.Execute(
                cmd.CommandId, cmd.Pair, "WJ10001", cmd.Relation, null, null, MapCode,
                new BondRepairVerifier.Operations(
                    () => false, () => false,
                    () => true, () => true,
                    () => { nativeWrites++; return true; },
                    () => { nativeWrites++; return true; },
                    _ => { nativeWrites++; return true; },
                    _ => { nativeWrites++; return true; },
                    () => 4, () => 4,
                    () => true));
        }

        // 1. Alias changed before execution -> SUPERSEDED, zero writes.
        var changedMap = new NativeHeroIdentitySnapshot(new Dictionary<string, string> { ["WJ10112"] = "WJ42" });
        var changedRes = RunGuarded(
            HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, changedMap, activeNormal),
            changedMap, activeNormal);
        Assert.Equal(BondRepairStatus.SUPERSEDED, changedRes.Status);
        Assert.Equal(0, nativeWrites);

        // 2. Alias disappeared (confirmed empty) -> SUPERSEDED, zero writes.
        var emptyMap = new NativeHeroIdentitySnapshot(new Dictionary<string, string>());
        var emptyRes = RunGuarded(
            HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, emptyMap, activeNormal),
            emptyMap, activeNormal);
        Assert.Equal(BondRepairStatus.SUPERSEDED, emptyRes.Status);
        Assert.Equal(0, nativeWrites);

        // 3. Identity capture failed (null) -> SUPERSEDED, zero writes.
        var unavailRes = RunGuarded(
            HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, null, activeNormal),
            null, activeNormal);
        Assert.Equal(BondRepairStatus.SUPERSEDED, unavailRes.Status);
        Assert.Equal(0, nativeWrites);

        // 4. Both endpoints became ACTIVE (BOTH_ENDPOINTS_ACTIVE conflict) -> SUPERSEDED, zero writes.
        var bothActive = new HashSet<string>(StringComparer.Ordinal) { "WJ10001", "WJ10104", "WJ10112", "WJ9" };
        var conflictRes = RunGuarded(
            HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, initialMap, bothActive),
            initialMap, bothActive);
        Assert.Equal(BondRepairStatus.SUPERSEDED, conflictRes.Status);
        Assert.Equal(0, nativeWrites);

        // 5. Target hero became deceased -> SUPERSEDED, zero writes.
        var deceasedRes = RunGuarded(
            enqueuedToken, initialMap, activeNormal,
            new HashSet<string>(StringComparer.Ordinal) { "WJ9" });
        Assert.Equal(BondRepairStatus.SUPERSEDED, deceasedRes.Status);
        Assert.Equal("target_deceased", deceasedRes.Reason);
        Assert.Equal(0, nativeWrites);

        // 6. Control: Midnight rollover (same session, unchanged valid identity map, alive targets) -> passes fence!
        var nextDayToken = HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, initialMap, activeNormal);
        Assert.Equal(enqueuedToken, nextDayToken);
        var okRes = RunGuarded(nextDayToken, initialMap, activeNormal);
        // Fake execute returns INCOMPLETE only because HasBond stays true after remove, proving remove WAS invoked.
        Assert.True(nativeWrites > 0, "Expected valid unchanged identity token to pass fence and invoke native remove");
    }

    [Fact]
    public void M2_F1_R2a_R2b_B01_to_B04_SharedActivePredicateAndTargetLivenessFence()
    {
        const string sessionId = "sess-r2ab";
        // Raw native roster dictionary contains deceased historical WJ10112 alongside active runtime WJ9,
        // Cao Pi (WJ10104), Cao Hong (WJ10031), Cao Ren (WJ10036), and player (WJ10001).
        var rawRosterDict = new[] { "WJ10001", "WJ10104", "WJ10112", "WJ9", "WJ10031", "WJ10036" };
        var activePredicateSet = new HashSet<string>(StringComparer.Ordinal)
        {
            "WJ10001", "WJ10104", "WJ9", "WJ10031", "WJ10036",
        };
        var identities = new NativeHeroIdentitySnapshot(new Dictionary<string, string> { ["WJ10112"] = "WJ9" });

        // DayTick active set via shared production predicate excludes deceased WJ10112.
        var dayTickActive = HeroIdentityNormalizer.SelectActiveHeroIds(() => rawRosterDict, activePredicateSet.Contains);
        Assert.NotNull(dayTickActive);
        Assert.DoesNotContain("WJ10112", dayTickActive!);
        var dayTickToken = HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, identities, dayTickActive);

        // Pre-repair active set via the EXACT same predicate matches DayTick token (no false conflict).
        var preRepairActive = HeroIdentityNormalizer.SelectActiveHeroIds(() => rawRosterDict, activePredicateSet.Contains);
        var preRepairToken = HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, identities, preRepairActive);
        Assert.Equal(dayTickToken, preRepairToken);

        // B01: A=WJ10104 <-> R=WJ9 passes identity guard without obsolete_capture.
        var cmdB01 = new RevokeRelation("cmd-b01", new HeroPair("WJ10104", "WJ9"), BondType.SWORN_BOND, RepairSnapshotId: dayTickToken);
        Assert.Null(BondRepairVerifier.CheckIdentityFence(cmdB01, preRepairToken, identities, preRepairActive));

        // B02: Independent control pair WJ10031 <-> WJ10036 passes across midnight with stable token.
        var cmdB02 = new RevokeRelation("cmd-b02", new HeroPair("WJ10031", "WJ10036"), BondType.SWORN_BOND, RepairSnapshotId: dayTickToken);
        Assert.Null(BondRepairVerifier.CheckIdentityFence(cmdB02, preRepairToken, identities, preRepairActive));

        // True conflict control: if BOTH WJ10112 and WJ9 genuinely become active, fence MUST still stop with SUPERSEDED.
        var bothActiveSet = new HashSet<string>(activePredicateSet, StringComparer.Ordinal) { "WJ10112" };
        var bothActiveLive = HeroIdentityNormalizer.SelectActiveHeroIds(() => rawRosterDict, bothActiveSet.Contains);
        var bothActiveToken = HeroIdentityNormalizer.ComputeRepairSnapshotToken(sessionId, identities, bothActiveLive);
        var conflictStop = BondRepairVerifier.CheckIdentityFence(cmdB01, bothActiveToken, identities, bothActiveLive);
        Assert.NotNull(conflictStop);
        Assert.Equal(BondRepairStatus.SUPERSEDED, conflictStop!.Status);

        // B03: Reading live roster throws after enqueue -> SelectActiveHeroIds returns null -> INCOMPLETE (retryable, zero writes).
        var failedActive = HeroIdentityNormalizer.SelectActiveHeroIds(
            () => throw new InvalidOperationException("native_roster_read_error"),
            activePredicateSet.Contains);
        Assert.Null(failedActive);
        var b03 = BondRepairVerifier.CheckIdentityFence(cmdB01, null, identities, failedActive);
        Assert.NotNull(b03);
        Assert.Equal(BondRepairStatus.INCOMPLETE, b03!.Status);
        Assert.Equal("live_roster_unavailable", b03.Reason);

        // B04: Target leaves active roster after enqueue (still present in raw dictionary) -> SUPERSEDED in both directions.
        var heroALeft = new HashSet<string>(activePredicateSet, StringComparer.Ordinal);
        heroALeft.Remove("WJ10104");
        var activeAfterALeft = HeroIdentityNormalizer.SelectActiveHeroIds(() => rawRosterDict, heroALeft.Contains);
        var b04a = BondRepairVerifier.CheckIdentityFence(cmdB01, preRepairToken, identities, activeAfterALeft);
        Assert.NotNull(b04a);
        Assert.Equal(BondRepairStatus.SUPERSEDED, b04a!.Status);
        Assert.Equal("target_not_active", b04a.Reason);

        var heroBLeft = new HashSet<string>(activePredicateSet, StringComparer.Ordinal);
        heroBLeft.Remove("WJ9");
        var activeAfterBLeft = HeroIdentityNormalizer.SelectActiveHeroIds(() => rawRosterDict, heroBLeft.Contains);
        var b04b = BondRepairVerifier.CheckIdentityFence(cmdB01, preRepairToken, identities, activeAfterBLeft);
        Assert.NotNull(b04b);
        Assert.Equal(BondRepairStatus.SUPERSEDED, b04b!.Status);
        Assert.Equal("target_not_active", b04b.Reason);
    }
}
