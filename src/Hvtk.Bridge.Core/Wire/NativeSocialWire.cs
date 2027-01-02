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
/// Mutable social bond that can be established or changed during play via
/// <see cref="SetRelation"/> or <see cref="RevokeRelation"/> (contract <c>BondType</c>). Excludes blood kinship.
/// </summary>
public enum BondType
{
    SWORN_BOND, BELOVED, LOVER, SPOUSE
}

/// <summary>
/// Independently nullable mutable-bond observations per owner (contract <c>NativeBondSnapshot</c>).
/// Null means unavailable; empty collection confirms absence. <see cref="Romance"/> carries only
/// <see cref="BondType.BELOVED"/> or <see cref="BondType.LOVER"/>. <see cref="UnclassifiedRomance"/>
/// carries confirmed unmarried-romantic partners whose subtype cannot be proven from native stage (D22),
/// and requires a non-null <see cref="Romance"/> map whenever non-empty (R1c).
/// </summary>
public sealed record NativeBondSnapshot
{
    public NativeBondSnapshot(
        IReadOnlyList<string>? Sworn = null,
        IReadOnlyDictionary<string, BondType>? Romance = null,
        IReadOnlyList<string>? Spouse = null,
        IReadOnlyList<string>? UnclassifiedRomance = null)
    {
        if (Romance != null && Romance.Values.Any(v => v is not (BondType.BELOVED or BondType.LOVER)))
            throw new ArgumentException("romance slot accepts only BELOVED or LOVER", nameof(Romance));
        if (UnclassifiedRomance != null && UnclassifiedRomance.Count > 0 && Romance == null)
            throw new ArgumentException("A nonempty unclassifiedRomance requires a complete romance map", nameof(UnclassifiedRomance));
        if (Romance != null && UnclassifiedRomance != null && UnclassifiedRomance.Any(Romance.ContainsKey))
            throw new ArgumentException("partner cannot appear in both romance and unclassifiedRomance", nameof(UnclassifiedRomance));
        this.Sworn = Sworn;
        this.Romance = Romance;
        this.Spouse = Spouse;
        this.UnclassifiedRomance = UnclassifiedRomance;
    }

    public IReadOnlyList<string>? Sworn { get; }
    public IReadOnlyDictionary<string, BondType>? Romance { get; }
    public IReadOnlyList<string>? Spouse { get; }
    public IReadOnlyList<string>? UnclassifiedRomance { get; }
}

/// <summary>
/// Verified native historical-to-runtime hero identity replacements (<c>FDJBDOAONLG.GNHKEFIMIMC</c>, M2 F1).
/// Null/omitted <see cref="DayTick.HeroIdentities"/> means unavailable; an empty <see cref="Replacements"/>
/// map means confirmed empty after world readiness.
/// </summary>
public sealed record NativeHeroIdentitySnapshot
{
    public NativeHeroIdentitySnapshot(IReadOnlyDictionary<string, string> Replacements)
    {
        if (Replacements == null)
            throw new ArgumentNullException(nameof(Replacements));
        foreach (var entry in Replacements)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Value))
                throw new ArgumentException("Hero identity replacement IDs must not be blank.", nameof(Replacements));
        }
        this.Replacements = Replacements;
    }

    public IReadOnlyDictionary<string, string> Replacements { get; }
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
/// Independent observations per owner. Missing sources remain unavailable.
/// </summary>
public sealed record NativeSocialSnapshot(
    NativePlayerRelationship? PlayerRelationship = null,
    IReadOnlyDictionary<string, NativeRelationLevel>? OutgoingLevels = null,
    NativeBondSnapshot? Bonds = null,
    NativeFamilySnapshot? ScenarioFamily = null,
    NativeFamilySnapshot? LiveFamily = null);

public enum SiblingRole { BROTHER, SISTER, SIBLING }

/// <summary>Distinct target IDs per source. Null is unreadable, empty is confirmed empty.</summary>
public sealed record NativeFamilySnapshot(
    IReadOnlyList<string>? Fathers = null,
    IReadOnlyList<string>? Mothers = null,
    IReadOnlyList<string>? Children = null,
    IReadOnlyDictionary<string, SiblingRole>? Siblings = null,
    IReadOnlyDictionary<string, int>? UnknownRoleCodes = null);

/// <summary>
/// Independently optional observations for one native clan/gentry record.
/// Null means unavailable; an empty list confirms an empty member set.
/// </summary>
public sealed record NativeClanSnapshot(
    string? HeadHeroId = null,
    IReadOnlyList<string>? MemberHeroIds = null);

/// <summary>
/// Player personal household observation scoped to <see cref="PrincipalHeroId"/>.
/// Null slots mean unavailable; empty lists confirm absence in that slot.
/// </summary>
public sealed record NativeHouseholdSnapshot(
    string PrincipalHeroId,
    IReadOnlyList<string>? RetainerHeroIds = null,
    IReadOnlyList<string>? BorrowedRetainerHeroIds = null);

/// <summary>
/// Optional runtime identity proof for the loaded scenario catalogue and anchor hero family records
/// (including deceased/absent anchors outside the playable roster).
/// </summary>
public sealed record NativeScenarioProfileSnapshot(
    string? ProfileId = null,
    string? HeroCatalogueSha256 = null,
    string? StoryHeroCatalogueSha256 = null,
    string? GentryCatalogueSha256 = null,
    IReadOnlyDictionary<string, NativeFamilySnapshot>? AnchorFamilies = null);
