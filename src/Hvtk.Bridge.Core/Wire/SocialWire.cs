using System.Text.Json.Serialization;

namespace Hvtk.Bridge.Wire;

public sealed record RelationMetrics(int Favor = 0, int Respect = 0, int Gratitude = 0, int Approval = 0);

public enum FamilyEvidenceSource
{
    SCENARIO,
    LIVE,
    CURATED_HISTORICAL,
}

public enum LookupCoverageNotice
{
    FAMILY_INCOMPLETE,
    CLAN_INCOMPLETE,
    HOUSEHOLD_INCOMPLETE,
}

public enum LookupFactCategory
{
    BOND,
    HOSTILE,
    FAMILY,
    HOUSEHOLD,
    CLAN,
}

[JsonConverter(typeof(LookupFactCodeConverter))]
public enum LookupFactCode
{
    Spouse,
    Lover,
    Beloved,
    SwornBond,
    Hostile,
    Father,
    Mother,
    Parent,
    Child,
    Brother,
    Sister,
    Sibling,
    Grandparent,
    Grandchild,
    ParentSibling,
    SiblingChild,
    FirstCousin,
    ParentFirstCousin,
    FirstCousinChild,
    HouseholdPrincipal,
    HouseholdRetainer,
    BorrowedRetainer,
    FellowRetainer,
    ClanHead,
    ClanMember,
    Clanmate,
    ClanAffiliation,
}

public enum LookupFactStatus
{
    ACTIVE,
    LAST_KNOWN,
    AT_SCENARIO_START,
}

public enum LookupFilter
{
    ALL,
    BONDS,
    FAMILY,
    CLAN,
    HOUSEHOLD,
    HOSTILE,
}

public enum LookupLineage
{
    PATERNAL,
    MATERNAL,
}

public enum LookupPartnerStatus
{
    ACTIVE,
    DECEASED,
    NOT_IN_PLAY,
}

public enum LookupSiblingCertainty
{
    FULL,
    HALF,
}

public sealed record LookupFact(
    LookupFactCategory Category,
    LookupFactCode Code,
    FamilyEvidenceSource? Source = null,
    LookupFactStatus Status = LookupFactStatus.ACTIVE,
    LookupLineage? Lineage = null,
    LookupSiblingCertainty? SiblingCertainty = null,
    string? ClanId = null);

public sealed record SocialLookupScore(
    RelationMetrics Metrics,
    RelationStage? RelationStage = null,
    RelationLevel? RelationLevel = null);

public sealed record SocialLookupRow(
    HeroRef Partner,
    LookupPartnerStatus PartnerStatus = LookupPartnerStatus.ACTIVE,
    SocialLookupScore? Score = null,
    IReadOnlyList<LookupFilter>? Filters = null,
    IReadOnlyList<LookupFact>? Facts = null)
{
    public IReadOnlyList<LookupFilter> Filters { get; init; } = Filters ?? Array.Empty<LookupFilter>();
    public IReadOnlyList<LookupFact> Facts { get; init; } = Facts ?? Array.Empty<LookupFact>();
}

public sealed record SocialLookup(
    string SelectedHeroId,
    string ViewerHeroId,
    IReadOnlyList<SocialLookupRow>? Rows = null,
    IReadOnlyList<LookupCoverageNotice>? CoverageNotices = null)
{
    public IReadOnlyList<SocialLookupRow> Rows { get; init; } = Rows ?? Array.Empty<SocialLookupRow>();
    public IReadOnlyList<LookupCoverageNotice> CoverageNotices { get; init; } = CoverageNotices ?? Array.Empty<LookupCoverageNotice>();
}

public sealed record SocialReason(string Code, IReadOnlyDictionary<string, string>? Params = null)
{
    public IReadOnlyDictionary<string, string> Params { get; init; } = Params ?? new Dictionary<string, string>();
}

public sealed record SocialEvent(
    long Id,
    GameDate Date,
    string Category,
    string Description,
    LocalizedText? LocalizedDescription = null,
    SocialReason? PrimaryReason = null,
    IReadOnlyList<SocialReason>? ReasonDetails = null)
{
    public IReadOnlyList<SocialReason> ReasonDetails { get; init; } = ReasonDetails ?? Array.Empty<SocialReason>();
}

public sealed record SocialJournal
{
    public SocialLookup? Lookup { get; init; }
    public IReadOnlyList<SocialEvent> RecentEvents { get; init; } = Array.Empty<SocialEvent>();
    public bool IsCrush { get; init; }
    public bool CanMarkCrush { get; init; }
    public IReadOnlyList<string> CrushHeroIds { get; init; } = Array.Empty<string>();
}

public sealed record SetPlayerCrushRequest(string HeroId, bool IsCrush);

public sealed record PlayerCrushStatus(string HeroId, bool IsCrush, IReadOnlyList<string>? CrushHeroIds = null)
{
    public IReadOnlyList<string> CrushHeroIds { get; init; } = CrushHeroIds ?? Array.Empty<string>();
}

public sealed record PlayerCrushes(IReadOnlyList<string>? CrushHeroIds = null)
{
    public IReadOnlyList<string> CrushHeroIds { get; init; } = CrushHeroIds ?? Array.Empty<string>();
}
