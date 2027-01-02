using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>
/// Pure, testable pre-mutation guard and post-mutation bidirectional readback verifier for
/// <see cref="RevokeRelation"/> commands (#68, R3). Stops before writing friendship levels when any
/// protection applies and never reports success without confirming both directions.
/// </summary>
internal static class BondRepairVerifier
{
    internal static BondRepairResult? CheckCapture(RevokeRelation command, string? current) =>
        !string.IsNullOrWhiteSpace(current) && current == command.RepairSnapshotId
            ? null
            : new BondRepairResult(command.CommandId, command.Pair, BondRepairStatus.SUPERSEDED, Reason: "obsolete_capture");

    /// <summary>
    /// Pre-mutation identity and target liveness fence (M2 F1 R2/R2a/R2b).
    /// Returns retryable <see cref="BondRepairStatus.INCOMPLETE"/> with zero writes if reading the
    /// live active roster failed (<paramref name="liveActiveHeroIds"/> is <see langword="null"/>),
    /// and <see cref="BondRepairStatus.SUPERSEDED"/> with zero writes if the session/identity token
    /// changed, either target is deceased or left the active roster, or either endpoint is conflicting.
    /// </summary>
    internal static BondRepairResult? CheckIdentityFence(
        RevokeRelation command,
        string? currentRepairSnapshotId,
        NativeHeroIdentitySnapshot? liveIdentities,
        IReadOnlySet<string>? liveActiveHeroIds,
        IReadOnlySet<string>? liveDeceasedHeroIds = null)
    {
        if (liveActiveHeroIds == null)
            return new BondRepairResult(command.CommandId, command.Pair, BondRepairStatus.INCOMPLETE, Reason: "live_roster_unavailable");

        if (CheckCapture(command, currentRepairSnapshotId) is { } captureStop)
            return captureStop;

        if (liveDeceasedHeroIds != null &&
            (liveDeceasedHeroIds.Contains(command.Pair.HeroA) || liveDeceasedHeroIds.Contains(command.Pair.HeroB)))
            return new BondRepairResult(command.CommandId, command.Pair, BondRepairStatus.SUPERSEDED, Reason: "target_deceased");

        if (!liveActiveHeroIds.Contains(command.Pair.HeroA) || !liveActiveHeroIds.Contains(command.Pair.HeroB))
            return new BondRepairResult(command.CommandId, command.Pair, BondRepairStatus.SUPERSEDED, Reason: "target_not_active");

        var conflicts = HeroIdentityNormalizer.FindConflictingEndpoints(liveIdentities, liveActiveHeroIds);
        if (conflicts.Contains(command.Pair.HeroA) || conflicts.Contains(command.Pair.HeroB))
            return new BondRepairResult(command.CommandId, command.Pair, BondRepairStatus.SUPERSEDED, Reason: "identity_conflict");

        return null;
    }

    internal static BondRepairStatus? CheckRoles(
        BondType requested, IReadOnlyCollection<BondType> current, bool writesLevels)
    {
        if (current.Contains(BondType.SPOUSE))
            return BondRepairStatus.SKIPPED_PROTECTED;
        // A newer romance must never inherit an obsolete command's friendship levels.
        if (current.Any(role => role != requested) && (writesLevels || requested != BondType.SWORN_BOND))
            return BondRepairStatus.SUPERSEDED;
        return null;
    }

    /// <summary>
    /// R2 / D22 snapshot role guard: inspects both classified slots and <see cref="NativeBondSnapshot.UnclassifiedRomance"/>
    /// before mutating or accepting readback. Returns a retryable <see cref="BondRepairStatus.INCOMPLETE"/> when a
    /// romantic repair lacks classified subtype proof, and protects active unclassified romance from friendship level writes.
    /// </summary>
    internal static BondRepairStatus? CheckSnapshotRoles(
        BondType requested,
        NativeBondSnapshot? bondsA,
        NativeBondSnapshot? bondsB,
        string heroA,
        string heroB,
        bool writesLevels)
    {
        if (bondsA?.Sworn == null || bondsA.Romance == null || bondsA.Spouse == null ||
            bondsB?.Sworn == null || bondsB.Romance == null || bondsB.Spouse == null)
            return BondRepairStatus.INCOMPLETE;

        static IEnumerable<BondType> RolesToward(NativeBondSnapshot snapshot, string partnerId)
        {
            if (snapshot.Sworn!.Contains(partnerId, StringComparer.Ordinal))
                yield return BondType.SWORN_BOND;
            if (snapshot.Romance!.TryGetValue(partnerId, out var romance))
                yield return romance;
            if (snapshot.Spouse!.Contains(partnerId, StringComparer.Ordinal))
                yield return BondType.SPOUSE;
        }

        var current = RolesToward(bondsA, heroB).Union(RolesToward(bondsB, heroA)).ToArray();
        var hasUnclassifiedRomance =
            (bondsA.UnclassifiedRomance?.Contains(heroB, StringComparer.Ordinal) == true) ||
            (bondsB.UnclassifiedRomance?.Contains(heroA, StringComparer.Ordinal) == true);

        if (current.Contains(BondType.SPOUSE))
            return BondRepairStatus.SKIPPED_PROTECTED;

        if (requested is BondType.BELOVED or BondType.LOVER &&
            hasUnclassifiedRomance &&
            !current.Contains(requested))
            return BondRepairStatus.INCOMPLETE;

        if (requested == BondType.SWORN_BOND && hasUnclassifiedRomance && writesLevels)
            return BondRepairStatus.SUPERSEDED;

        return CheckRoles(requested, current, writesLevels);
    }

    internal static bool? SharedChild(
        HeroPair pair, ISet<string> first, ISet<string> second,
        IEnumerable<(string Id, string? Father, string? Mother)> roster)
    {
        if (first.Overlaps(second)) return true;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, father, mother) in roster)
        {
            if (!seen.Add(id)) return null;
            var viaA = father == pair.HeroA || mother == pair.HeroA;
            var viaB = father == pair.HeroB || mother == pair.HeroB;
            if ((viaA || first.Contains(id)) && (viaB || second.Contains(id))) return true;
            if (viaA != first.Contains(id) || viaB != second.Contains(id)) return null;
        }
        if (!seen.Contains(pair.HeroA) || !seen.Contains(pair.HeroB) ||
            !first.IsSubsetOf(seen) || !second.IsSubsetOf(seen)) return null;
        return false;
    }

    // Scoped to a single command and world. Only a witnessed removal can authorize a later level retry.
    internal sealed class Progress
    {
        public bool ClearedA;
        public bool ClearedB;
        public bool LevelsPending;
        public int? PriorA;
        public int? PriorB;
    }

    internal sealed record Operations(
        Func<bool?> IsActiveSpouse,
        Func<bool?> IsProtectedChildState,
        Func<bool?> HasBondFirstToSecond,
        Func<bool?> HasBondSecondToFirst,
        Func<bool> RemoveFirstToSecond,
        Func<bool> RemoveSecondToFirst,
        Func<int, bool> WriteLevelFirstToSecond,
        Func<int, bool> WriteLevelSecondToFirst,
        Func<int?> ReadLevelFirstToSecond,
        Func<int?> ReadLevelSecondToFirst,
        Func<bool> ProtectedRolesIntact);

    public static BondRepairResult Execute(
        string commandId,
        HeroPair pair,
        string? playerId,
        BondType relation,
        RelationLevel? restoredLevelAToB,
        RelationLevel? restoredLevelBToA,
        Func<RelationLevel, int?> mapLevelCode,
        Operations ops,
        Progress? progress = null)
    {
        progress ??= new Progress();
        if (string.IsNullOrWhiteSpace(playerId))
            return Result(BondRepairStatus.INCOMPLETE, "player_unavailable");
        if (relation == BondType.SPOUSE)
            return Result(BondRepairStatus.SKIPPED_PROTECTED, "spouse_disallowed");
        if (string.Equals(pair.HeroA, playerId, StringComparison.Ordinal) ||
            string.Equals(pair.HeroB, playerId, StringComparison.Ordinal))
            return Result(BondRepairStatus.SKIPPED_PROTECTED, "player_exempt");

        var spouse = ops.IsActiveSpouse();
        if (spouse == null)
            return Result(BondRepairStatus.INCOMPLETE, "spouse_check_unavailable");
        if (spouse == true)
            return Result(BondRepairStatus.SKIPPED_PROTECTED, "active_spouse");

        if (relation is BondType.BELOVED or BondType.LOVER)
        {
            var childProtected = ops.IsProtectedChildState();
            if (childProtected == null)
                return Result(BondRepairStatus.INCOMPLETE, "child_check_unavailable");
            if (childProtected == true)
                return Result(BondRepairStatus.SKIPPED_PROTECTED, "shared_child_protected");
        }

        var hadA = ops.HasBondFirstToSecond();
        var hadB = ops.HasBondSecondToFirst();
        if (hadA == null || hadB == null)
            return Result(BondRepairStatus.INCOMPLETE, "bond_read_unavailable");

        int? expectedCodeA = null;
        if (restoredLevelAToB is { } lvlA)
        {
            expectedCodeA = mapLevelCode(lvlA);
            if (expectedCodeA == null)
                return Result(BondRepairStatus.INCOMPLETE, "unsupported_level_a");
        }
        int? expectedCodeB = null;
        if (restoredLevelBToA is { } lvlB)
        {
            expectedCodeB = mapLevelCode(lvlB);
            if (expectedCodeB == null)
                return Result(BondRepairStatus.INCOMPLETE, "unsupported_level_b");
        }

        if ((hadA == true && progress.ClearedA) || (hadB == true && progress.ClearedB))
            return Result(BondRepairStatus.SUPERSEDED, "bond_reappeared");

        var alreadyAbsent = hadA == false && hadB == false;
        var priorA = expectedCodeA.HasValue ? ops.ReadLevelFirstToSecond() : null;
        var priorB = expectedCodeB.HasValue ? ops.ReadLevelSecondToFirst() : null;
        if (alreadyAbsent && (priorA != expectedCodeA || priorB != expectedCodeB))
        {
            if (!progress.LevelsPending ||
                (priorA != expectedCodeA && priorA != progress.PriorA) ||
                (priorB != expectedCodeB && priorB != progress.PriorB))
                return Result(BondRepairStatus.SUPERSEDED, "levels_changed");
        }
        if (!alreadyAbsent)
        {
            if (hadA == true && !ops.RemoveFirstToSecond())
                return Result(BondRepairStatus.INCOMPLETE, "remove_failed_a_to_b");
            progress.ClearedA = true;
            if (hadB == true && !ops.RemoveSecondToFirst())
                return Result(BondRepairStatus.INCOMPLETE, "remove_failed_b_to_a");

            progress.ClearedB = true;
            var afterA = ops.HasBondFirstToSecond();
            var afterB = ops.HasBondSecondToFirst();
            if (afterA != false || afterB != false)
                return Result(BondRepairStatus.INCOMPLETE, "bond_still_present_after_remove");
            progress.PriorA = priorA;
            progress.PriorB = priorB;
            progress.LevelsPending = true;
        }

        var wroteAnyLevel = false;
        if (expectedCodeA is { } codeA)
        {
            var currentA = ops.ReadLevelFirstToSecond();
            if (currentA != codeA)
            {
                if (!ops.WriteLevelFirstToSecond(codeA))
                    return Result(BondRepairStatus.INCOMPLETE, "level_write_failed_a_to_b");
                wroteAnyLevel = true;
            }
            if (ops.ReadLevelFirstToSecond() != codeA)
                return Result(BondRepairStatus.INCOMPLETE, "level_verify_failed_a_to_b");
        }
        if (expectedCodeB is { } codeB)
        {
            var currentB = ops.ReadLevelSecondToFirst();
            if (currentB != codeB)
            {
                if (!ops.WriteLevelSecondToFirst(codeB))
                    return Result(BondRepairStatus.INCOMPLETE, "level_write_failed_b_to_a");
                wroteAnyLevel = true;
            }
            if (ops.ReadLevelSecondToFirst() != codeB)
                return Result(BondRepairStatus.INCOMPLETE, "level_verify_failed_b_to_a");
        }

        if (!ops.ProtectedRolesIntact())
            return Result(BondRepairStatus.INCOMPLETE, "protected_role_check_failed");

        progress.LevelsPending = false;
        return Result(
            alreadyAbsent && !wroteAnyLevel ? BondRepairStatus.ALREADY_APPLIED : BondRepairStatus.APPLIED,
            reason: null);

        BondRepairResult Result(BondRepairStatus status, string? reason) =>
            new(
                CommandId: commandId,
                Pair: pair,
                Status: status,
                RestoredLevelAToB: status is BondRepairStatus.APPLIED or BondRepairStatus.ALREADY_APPLIED ? restoredLevelAToB : null,
                RestoredLevelBToA: status is BondRepairStatus.APPLIED or BondRepairStatus.ALREADY_APPLIED ? restoredLevelBToA : null,
                Reason: reason);
    }
}
