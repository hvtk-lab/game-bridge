namespace Hvtk.Bridge.Wire;

/// <summary>Directional native relationship level (contract <c>RelationLevel</c>).</summary>
public enum RelationLevel
{
    ANTAGONISTIC, GRUDGE, AT_ODDS, UNACQUAINTED, ACQUAINTED, FRIEND, GOOD_FRIEND, BEST_FRIEND, BONDED
}

/// <summary>
/// Native progression stage for the player pair (contract <c>RelationStage</c>).
/// The stage determines its path locally; no path is sent on the wire.
/// </summary>
public enum RelationStage
{
    NONE, FRIEND, GOOD_FRIEND, BEST_FRIEND,
    OPPOSITE_SEX_FRIEND, OPPOSITE_SEX_GOOD_FRIEND, OPPOSITE_SEX_BEST_FRIEND,
    BROTHER, GOOD_BROTHER, BEST_BROTHER,
    GIRLFRIEND, COUPLE, SOULMATE, LOVE_UNTIL_DEATH, LOVER,
    SAME_BLOOD, SAME_BLOOD_BETTER, SAME_BLOOD_BEST
}

/// <summary>
/// The single normalized special role of a partner relative to the owner
/// (contract <c>SpecialRelationType</c>). <c>BROTHER</c> here denotes
/// kinship, unlike the player-progression stage of the same name.
/// </summary>
public enum SpecialRelationType
{
    FATHER, MOTHER, CHILD, BROTHER, SISTER, SWORN_BOND, LOVER, SPOUSE
}

/// <summary>
/// A recognized directional level or the unmapped native code observed in
/// its place. Exactly one of the two must be present.
/// </summary>
public sealed record NativeRelationLevel
{
    public NativeRelationLevel(RelationLevel? level = null, int? unknownCode = null)
    {
        if ((level != null) == (unknownCode != null))
            throw new ArgumentException("Provide exactly one of level or unknownCode.");
        Level = level;
        UnknownCode = unknownCode;
    }

    public RelationLevel? Level { get; init; }
    public int? UnknownCode { get; init; }

    public static NativeRelationLevel Known(RelationLevel level) => new(level: level);
    public static NativeRelationLevel Unknown(int unknownCode) => new(unknownCode: unknownCode);
}

/// <summary>
/// A recognized player-pair stage or the unmapped native code observed in
/// its place. Exactly one of the two must be present.
/// </summary>
public sealed record NativeRelationStage
{
    public NativeRelationStage(RelationStage? stage = null, int? unknownCode = null)
    {
        if ((stage != null) == (unknownCode != null))
            throw new ArgumentException("Provide exactly one of stage or unknownCode.");
        Stage = stage;
        UnknownCode = unknownCode;
    }

    public RelationStage? Stage { get; init; }
    public int? UnknownCode { get; init; }

    public static NativeRelationStage Known(RelationStage stage) => new(stage: stage);
    public static NativeRelationStage Unknown(int unknownCode) => new(unknownCode: unknownCode);
}

/// <summary>
/// One complete native read of the four player counters. Every counter is
/// required: a partial read must never decode as zero for a missing counter.
/// </summary>
public sealed record NativePlayerMetrics(int Favor, int Respect, int Gratitude, int Approval);

/// <summary>
/// Atomic native observation of an NPC relative to the session player:
/// type, stage, displayed level, the four metrics and the native total are
/// read together or not at all.
/// </summary>
public sealed record NativePlayerRelationship(
    HeroRelationType Type,
    NativeRelationStage Stage,
    NativeRelationLevel Level,
    NativePlayerMetrics Metrics,
    int Total);

/// <summary>
/// Complete native observations per owner. A null field means the source was
/// unavailable in this read; an empty map confirms absence. The three fields
/// are independent: omitting one never suppresses the others. Neither map
/// may contain the owning hero.
/// </summary>
public sealed record NativeSocialSnapshot(
    NativePlayerRelationship? PlayerRelationship = null,
    IReadOnlyDictionary<string, NativeRelationLevel>? OutgoingLevels = null,
    IReadOnlyDictionary<string, SpecialRelationType>? SpecialRelations = null);

/// <summary>
/// Maps raw native codes from the surveyed build (Unity 2021.3.43f1c1,
/// metadata v31) onto contract vocabulary. Unmapped codes are preserved as
/// unknown codes inside the wrappers, never clamped or reinterpreted.
/// Re-verify on every new game build; see docs/native/binding-map.md.
/// </summary>
public static class NativeRelationCodes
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

    /// <summary>Directional level dictionary codes run from -3 (antagonistic) to 5 (bonded).</summary>
    public static bool TryMapLevel(int code, out RelationLevel level)
    {
        var mapped = code switch
        {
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

    /// <summary>Wraps a raw stage code as a known stage or a preserved unknown code.</summary>
    public static NativeRelationStage MapStage(int code) =>
        code >= 0 && code < StagesByCode.Length
            ? NativeRelationStage.Known(StagesByCode[code])
            : NativeRelationStage.Unknown(code);
}
