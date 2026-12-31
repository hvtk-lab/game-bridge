using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>
/// Pure, testable pre-mutation guard and post-mutation bidirectional readback verifier for
/// <see cref="RevokeRelation"/> commands (#68, R3). Stops before writing friendship levels when any
/// protection applies and never reports success without confirming both directions.
/// </summary>
internal static class BondRepairVerifier
{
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
        Operations ops)
    {
        if (relation == BondType.SPOUSE)
            return Result(BondRepairStatus.SKIPPED_PROTECTED, "spouse_disallowed");
        if (!string.IsNullOrWhiteSpace(playerId) &&
            (string.Equals(pair.HeroA, playerId, StringComparison.Ordinal) ||
             string.Equals(pair.HeroB, playerId, StringComparison.Ordinal)))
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

        var alreadyAbsent = hadA == false && hadB == false;
        if (!alreadyAbsent)
        {
            if (hadA == true && !ops.RemoveFirstToSecond())
                return Result(BondRepairStatus.INCOMPLETE, "remove_failed_a_to_b");
            if (hadB == true && !ops.RemoveSecondToFirst())
                return Result(BondRepairStatus.INCOMPLETE, "remove_failed_b_to_a");

            var afterA = ops.HasBondFirstToSecond();
            var afterB = ops.HasBondSecondToFirst();
            if (afterA != false || afterB != false)
                return Result(BondRepairStatus.INCOMPLETE, "bond_still_present_after_remove");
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
