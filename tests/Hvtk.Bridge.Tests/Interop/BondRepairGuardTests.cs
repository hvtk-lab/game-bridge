using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.World;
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
}
