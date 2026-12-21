namespace Hvtk.Bridge.Wire;

public sealed record RelationMetrics(int Favor = 0, int Respect = 0, int Gratitude = 0, int Approval = 0);

public enum HeroRelationType
{
    STRANGER, ACQUAINTANCE, FRIEND, CLOSE_FRIEND, SWORN_SIBLING, LOVER, SPOUSE, PARENT, CHILD, SIBLING, RIVAL, SWORN_BOND, HOSTILE, ACQUAINTED, BROTHER, SISTER, CHILDREN, FATHER, MOTHER
}

public sealed record SocialRelationship(HeroRef HeroA, HeroRef HeroB, HeroRelationType RelationType, RelationMetrics Metrics, string? RelationLevel = null);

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
    public IReadOnlyList<SocialRelationship> Relationships { get; init; } = Array.Empty<SocialRelationship>();
    public IReadOnlyList<SocialEvent> RecentEvents { get; init; } = Array.Empty<SocialEvent>();
    public bool IsCrush { get; init; }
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
