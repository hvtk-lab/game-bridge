namespace Hvtk.Bridge.Wire;

public static class WireProtocol
{
    public const int Version = 3;
}

public sealed record SessionSyncRequest(CampaignRef Campaign, GameDate CurrentDate, HeroRef PlayerHero, long? SessionEpoch = null, int SchemaVersion = WireProtocol.Version);

public sealed record SessionSyncResponse(string CampaignKey, string ServerVersion, int? RewoundFromDay = null, long? SessionEpoch = null);

public sealed record ServerIdentity(string Application, string Version, int ProtocolVersion, string Status);

public sealed record SocialSettings(
    int InteractionsPerHeroPerYear = 15,
    int SocialIntervalDays = 7,
    int MaxSwornSiblings = 3,
    int MaxRomanceAgeGap = 15,
    int AnnualDecayRatePercent = 5,
    string ConflictLevel = "NORMAL",
    bool AllowPlayerSwornProposals = true,
    bool AllowPlayerRomanceProposals = true,
    bool ShowNpcMilestoneNotifications = true);
