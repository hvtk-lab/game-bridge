namespace Hvtk.Bridge.Wire;

/// <summary>Directional native relationship level (contract <c>RelationLevel</c>).</summary>
public enum RelationLevel
{
    ANTAGONISTIC, GRUDGE, AT_ODDS, UNACQUAINTED, ACQUAINTED, FRIEND, GOOD_FRIEND, BEST_FRIEND, BONDED,
    BITTER_ENEMIES, MORTAL_ENEMIES, BLOOD_FEUD, KINDRED, LIFEBOUND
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
    FATHER, MOTHER, CHILD, BROTHER, SISTER, SWORN_BOND, BELOVED, LOVER, SPOUSE
}

/// <summary>
/// Mutable social bond that can be established or changed during play via
/// <see cref="SetRelation"/> (contract <c>BondType</c>). Excludes blood kinship.
/// </summary>
public enum BondType
{
    SWORN_BOND, BELOVED, LOVER, SPOUSE
}

/// <summary>Derived extended kinship label from the viewer's perspective (contract <c>KinshipKind</c>).</summary>
public enum KinshipKind
{
    GRANDPARENT, GRANDCHILD, UNCLE_AUNT, NEPHEW_NIECE, STEP_PARENT, STEP_CHILD,
    FIRST_COUSIN, PARENT_IN_LAW, CHILD_IN_LAW, CLANMATE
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

    public RelationLevel? Level { get; }
    public int? UnknownCode { get; }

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

    public RelationStage? Stage { get; }
    public int? UnknownCode { get; }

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
/// stage, displayed level, the four metrics and the native total are
/// read together or not at all.
/// </summary>
public sealed record NativePlayerRelationship(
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
