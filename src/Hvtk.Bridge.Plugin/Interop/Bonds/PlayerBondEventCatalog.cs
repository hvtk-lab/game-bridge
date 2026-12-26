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

    // Native stage enum (NICEEFBKNMH) member set on the NPC hero when a
    // player bond is persisted directly, mirroring the clean native controls:
    // SWORN_BOND -> Brother (7), BELOVED -> GirlFriend (10),
    // SPOUSE -> Couple (11), LOVER -> Lover (14).
    public static string? StageNameFor(BondType relation) =>
        relation switch
        {
            BondType.SWORN_BOND => "Brother",
            BondType.BELOVED => "GirlFriend",
            BondType.SPOUSE => "Couple",
            BondType.LOVER => "Lover",
            _ => null,
        };

    // BELOVED always routes to unmarried confession (1172008 / GirlFriend).
    // LOVER routes by npcHasSpouse to support married extramarital affairs (1197308 / Lover)
    // alongside unmarried fallback. Unmarried server confessions emit BELOVED since server#55.
    public static IReadOnlyList<string> SelectEventIds(
        BondType relation,
        bool npcHasSpouse) =>
        relation switch
        {
            BondType.SWORN_BOND => SwornEventIds,
            BondType.BELOVED => ConfessUnmarriedEventIds,
            BondType.LOVER => npcHasSpouse ? ConfessMarriedEventIds : ConfessUnmarriedEventIds,
            BondType.SPOUSE => MarryMissionEventIds,
            _ => Array.Empty<string>(),
        };
}
