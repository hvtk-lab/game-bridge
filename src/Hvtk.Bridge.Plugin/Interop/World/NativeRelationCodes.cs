using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.World;

/// <summary>
/// Translates build-specific native codes and display text into contract
/// vocabulary. This is the only place numeric native codes are interpreted;
/// Core/Wire stays build-independent. Raw codes from the surveyed build
/// (Unity 2021.3.43f1c1, metadata v31): stage enum codes 0–17 and
/// directional level codes −6…5. Unmapped values are preserved as unknown
/// codes, never clamped. Re-verify on every new game build; see
/// docs/native/binding-map.md.
/// </summary>
internal static class NativeRelationCodes
{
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

    // The native type resolver returns localized display text. Only exact
    // contract names and display literals evidenced in the surveyed build's
    // metadata map to a contract type; anything else is unmapped so the
    // caller omits the observation and logs the raw text for live mapping.
    private static readonly Dictionary<string, HeroRelationType> DisplayedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["STRANGER"] = HeroRelationType.STRANGER,
        ["ACQUAINTED"] = HeroRelationType.ACQUAINTED,
        ["FRIEND"] = HeroRelationType.FRIEND,
        // Verified display labels from COAEICEFHJA.DDADPOEFEJI() + English.json.
        // Stage and level carry the exact progression separately.
        ["Unacquainted"] = HeroRelationType.STRANGER,
        ["Good Friend"] = HeroRelationType.FRIEND,
        ["Best Friend"] = HeroRelationType.FRIEND,
        ["Confidant"] = HeroRelationType.FRIEND,
        ["Sworn"] = HeroRelationType.SWORN_BOND,
        ["Kindred"] = HeroRelationType.SWORN_BOND,
        ["Lifebound"] = HeroRelationType.SWORN_BOND,
        ["Beloved"] = HeroRelationType.LOVER,
        ["Soulmate"] = HeroRelationType.SPOUSE,
        ["Devoted"] = HeroRelationType.SPOUSE,
        ["At Odds"] = HeroRelationType.HOSTILE,
        ["Grudge"] = HeroRelationType.HOSTILE,
        ["Antagonistic"] = HeroRelationType.HOSTILE,
        ["Bitter Enemies"] = HeroRelationType.HOSTILE,
        ["Mortal Enemies"] = HeroRelationType.HOSTILE,
        ["Blood Feud"] = HeroRelationType.HOSTILE,
        ["SWORN_BOND"] = HeroRelationType.SWORN_BOND,
        ["BROTHER"] = HeroRelationType.BROTHER,
        ["SISTER"] = HeroRelationType.SISTER,
        ["CHILDREN"] = HeroRelationType.CHILDREN,
        ["FATHER"] = HeroRelationType.FATHER,
        ["MOTHER"] = HeroRelationType.MOTHER,
        ["LOVER"] = HeroRelationType.LOVER,
        ["SPOUSE"] = HeroRelationType.SPOUSE,
        ["HOSTILE"] = HeroRelationType.HOSTILE,
        ["My friend"] = HeroRelationType.FRIEND,
        ["My Brother"] = HeroRelationType.BROTHER,
        ["My Sister"] = HeroRelationType.SISTER,
        ["My Father"] = HeroRelationType.FATHER,
        ["My Mother"] = HeroRelationType.MOTHER,
        ["My Child"] = HeroRelationType.CHILDREN,
        ["My Sworn Brother"] = HeroRelationType.SWORN_BOND,
        ["My Sworn Sister"] = HeroRelationType.SWORN_BOND,
        ["My Wife"] = HeroRelationType.SPOUSE,
    };

    /// <summary>
    /// Maps native displayed relation-type text to contract vocabulary.
    /// Returns false for empty or unrecognized text; never guesses.
    /// </summary>
    public static bool TryMapDisplayedType(string? displayed, out HeroRelationType type)
    {
        type = default;
        if (string.IsNullOrWhiteSpace(displayed))
            return false;
        return DisplayedTypes.TryGetValue(displayed.Trim(), out type);
    }
}
