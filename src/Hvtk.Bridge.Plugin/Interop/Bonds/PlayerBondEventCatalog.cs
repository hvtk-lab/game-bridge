using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

public static class PlayerBondEventCatalog
{
    public const string SwornCeremonyEventId = "1915805";
    public const string SwornCeremonyMissionId = "1000705";
    public const string SwornCeremonyConversationId = "10149405";

    // Vanilla wedding missions behind the lover/spouse ceremony events:
    // 1000105 "The Wedding" (preparation) and 1000405 "Hold the Wedding";
    // the wedding ceremony conversation itself is 10147705.
    public const string WeddingPrepMissionId = "1000105";
    public const string WeddingHoldMissionId = "1000405";
    public const string WeddingConversationId = "10147705";

    public static readonly IReadOnlyList<string> RomanceMissionIds = new[]
    {
        WeddingPrepMissionId,
        WeddingHoldMissionId,
    };

    public static readonly IReadOnlyList<string> SwornEventIds = new[]
    {
        "1612805", "1916305", "1920205",
    };

    public static readonly IReadOnlyList<string> ConfessUnmarriedEventIds = new[]
    {
        "1172008",
    };

    public static readonly IReadOnlyList<string> ConfessMarriedEventIds = new[]
    {
        "1197308",
    };

    public static readonly IReadOnlyList<string> MarryMissionEventIds = new[]
    {
        "1888805", "1897805", "1901005",
    };

    public static HeroRelationType Normalize(HeroRelationType relationType) =>
        relationType == HeroRelationType.SWORN_BOND ? HeroRelationType.SWORN_SIBLING : relationType;

    // Native stage enum (NICEEFBKNMH) member set on the NPC hero when a
    // player bond is persisted directly, mirroring the clean native
    // controls (wife stage = Couple). Null keeps the current stage.
    public static string? StageNameFor(HeroRelationType relationType) =>
        Normalize(relationType) switch
        {
            HeroRelationType.SWORN_SIBLING => "Brother",
            HeroRelationType.SPOUSE => "Couple",
            HeroRelationType.LOVER => "Lover",
            _ => null,
        };

    public static IReadOnlyList<string> SelectEventIds(
        HeroRelationType relationType,
        bool npcHasSpouse) =>
        Normalize(relationType) switch
        {
            HeroRelationType.SWORN_SIBLING => SwornEventIds,
            HeroRelationType.LOVER => npcHasSpouse ? ConfessMarriedEventIds : ConfessUnmarriedEventIds,
            HeroRelationType.SPOUSE => MarryMissionEventIds,
            _ => Array.Empty<string>(),
        };
}
