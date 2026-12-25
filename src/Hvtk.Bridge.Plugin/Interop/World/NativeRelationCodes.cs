using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.World;

/// <summary>
/// Translates build-specific numeric native codes into contract vocabulary.
/// This is the only place numeric native codes are interpreted; Core/Wire
/// stays build-independent. Raw codes from the surveyed build (Unity
/// 2021.3.43f1c1, metadata v31): stage enum codes 0–17 and directional level
/// codes −6…5 (plus player sworn levels 6–7). Unmapped values are preserved
/// as unknown codes, never clamped. Player relation types are resolved from
/// numeric stage, representative score, metrics and normalized family roles —
/// never from localized display text. Re-verify on every new game build;
/// see docs/native/binding-map.md.
/// </summary>
internal static class NativeRelationCodes
{
    internal const int HostileRepresentativeScoreExclusiveUpperBound = -50;
    private static readonly RelationStage[] StagesByCode =
    {
        RelationStage.NONE,                  // 0
        RelationStage.FRIEND,                // 1
        RelationStage.OPPOSITE_SEX_FRIEND,   // 2
        RelationStage.GOOD_FRIEND,           // 3
        RelationStage.OPPOSITE_SEX_GOOD_FRIEND, // 4
        RelationStage.BEST_FRIEND,           // 5
        RelationStage.OPPOSITE_SEX_BEST_FRIEND, // 6
        RelationStage.BROTHER,               // 7
        RelationStage.GOOD_BROTHER,          // 8
        RelationStage.BEST_BROTHER,          // 9
        RelationStage.GIRLFRIEND,            // 10
        RelationStage.COUPLE,                // 11
        RelationStage.SOULMATE,              // 12
        RelationStage.LOVE_UNTIL_DEATH,      // 13
        RelationStage.LOVER,                 // 14
        RelationStage.SAME_BLOOD,            // 15
        RelationStage.SAME_BLOOD_BETTER,     // 16
        RelationStage.SAME_BLOOD_BEST,       // 17
    };

    /// <summary>Map observed levels independently of the relationship stage.</summary>
    public static bool TryMapLevel(int code, out RelationLevel level)
    {
        var mapped = code switch
        {
            -6 => RelationLevel.BLOOD_FEUD,
            -5 => RelationLevel.MORTAL_ENEMIES,
            -4 => RelationLevel.BITTER_ENEMIES,
            -3 => RelationLevel.ANTAGONISTIC,
            -2 => RelationLevel.GRUDGE,
            -1 => RelationLevel.AT_ODDS,
            0 => RelationLevel.UNACQUAINTED,
            1 => RelationLevel.ACQUAINTED,
            2 => RelationLevel.FRIEND,
            3 => RelationLevel.GOOD_FRIEND,
            4 => RelationLevel.BEST_FRIEND,
            5 => RelationLevel.BONDED,
            _ => (RelationLevel?)null,
        };
        level = mapped ?? default;
        return mapped != null;
    }

    /// <summary>Wraps a raw level code as a known level or a preserved unknown code.</summary>
    public static NativeRelationLevel MapLevel(int code) =>
        TryMapLevel(code, out var level) ? NativeRelationLevel.Known(level) : NativeRelationLevel.Unknown(code);

    // Levels 6 and 7 were verified on the player sworn path only.
    public static NativeRelationLevel MapPlayerLevel(HeroRelationType type, int code) =>
        (type, code) switch
        {
            (HeroRelationType.SWORN_BOND, 6) => NativeRelationLevel.Known(RelationLevel.KINDRED),
            (HeroRelationType.SWORN_BOND, 7) => NativeRelationLevel.Known(RelationLevel.LIFEBOUND),
            _ => MapLevel(code),
        };

    /// <summary>Wraps a raw stage code as a known stage or a preserved unknown code.</summary>
    public static NativeRelationStage MapStage(int code) =>
        code >= 0 && code < StagesByCode.Length
            ? NativeRelationStage.Known(StagesByCode[code])
            : NativeRelationStage.Unknown(code);

    /// <summary>
    /// Resolves the contract player-pair relation type from locale-independent
    /// numeric native data, matching <c>COAEICEFHJA.DDADPOEFEJI()</c> order:
    /// representative score &lt; −50 maps to <see cref="HeroRelationType.HOSTILE"/>
    /// before switching on stage enum code 0–17. Kinship stages (15–17) require
    /// an exact family role in <paramref name="specialRelations"/>. Returns
    /// <c>false</c> for unknown stage codes or unresolved kinship; never guesses.
    /// </summary>
    public static bool TryResolvePlayerType(
        int stageCode,
        int representativeScore,
        RelationMetrics metrics,
        IReadOnlyDictionary<string, SpecialRelationType>? specialRelations,
        string playerId,
        out HeroRelationType type)
    {
        if (representativeScore < HostileRepresentativeScoreExclusiveUpperBound)
        {
            type = HeroRelationType.HOSTILE;
            return true;
        }

        switch (stageCode)
        {
            case 0:
                var sum = (long)metrics.Favor + metrics.Respect + metrics.Gratitude + metrics.Approval;
                type = sum > 0 ? HeroRelationType.ACQUAINTED : HeroRelationType.STRANGER;
                return true;
            case >= 1 and <= 6:
                type = HeroRelationType.FRIEND;
                return true;
            case >= 7 and <= 9:
                type = HeroRelationType.SWORN_BOND;
                return true;
            case 10 or 14:
                type = HeroRelationType.LOVER;
                return true;
            case >= 11 and <= 13:
                type = HeroRelationType.SPOUSE;
                return true;
            case >= 15 and <= 17:
                if (specialRelations != null && specialRelations.TryGetValue(playerId, out var role))
                {
                    var mapped = role switch
                    {
                        SpecialRelationType.FATHER => HeroRelationType.FATHER,
                        SpecialRelationType.MOTHER => HeroRelationType.MOTHER,
                        SpecialRelationType.CHILD => HeroRelationType.CHILDREN,
                        SpecialRelationType.BROTHER => HeroRelationType.BROTHER,
                        SpecialRelationType.SISTER => HeroRelationType.SISTER,
                        _ => (HeroRelationType?)null,
                    };
                    if (mapped != null)
                    {
                        type = mapped.Value;
                        return true;
                    }
                }
                type = default;
                return false;
            default:
                type = default;
                return false;
        }
    }
}
