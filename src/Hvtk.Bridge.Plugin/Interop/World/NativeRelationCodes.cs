using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.World;

/// <summary>
/// Translates build-specific numeric native codes into contract vocabulary.
/// This is the only place numeric native codes are interpreted; Core/Wire
/// stays build-independent. Raw codes from the surveyed build (Unity
/// 2021.3.43f1c1, metadata v31): stage enum codes 0–17 and directional level
/// codes −6…5 (plus player sworn levels 6–7). Unmapped values are preserved
/// as unknown codes, never clamped. Re-verify on every new game build;
/// see docs/native/binding-map.md.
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

    // Levels 6 and 7 were verified on the player sworn path (stage codes 7–9) only.
    public static NativeRelationLevel MapPlayerLevel(int stageCode, int code) =>
        (stageCode is >= 7 and <= 9, code) switch
        {
            (true, 6) => NativeRelationLevel.Known(RelationLevel.KINDRED),
            (true, 7) => NativeRelationLevel.Known(RelationLevel.LIFEBOUND),
            _ => MapLevel(code),
        };

    /// <summary>Maps positive friendship restoration levels to native `RelationLevels` codes (1–4).</summary>
    public static bool TryToFriendshipCode(RelationLevel level, out int code)
    {
        var mapped = level switch
        {
            RelationLevel.ACQUAINTED => 1,
            RelationLevel.FRIEND => 2,
            RelationLevel.GOOD_FRIEND => 3,
            RelationLevel.BEST_FRIEND => 4,
            _ => (int?)null,
        };
        code = mapped ?? 0;
        return mapped != null;
    }

    /// <summary>Wraps a raw stage code as a known stage or a preserved unknown code.</summary>
    public static NativeRelationStage MapStage(int code) =>
        code >= 0 && code < StagesByCode.Length
            ? NativeRelationStage.Known(StagesByCode[code])
            : NativeRelationStage.Unknown(code);
}
