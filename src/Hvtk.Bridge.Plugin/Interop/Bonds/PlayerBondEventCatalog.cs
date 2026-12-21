using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

public static class PlayerBondEventCatalog
{
    public const string SwornCeremonyEventId = "1915805";
    public const string SwornCeremonyMissionId = "1000705";
    public const string SwornCeremonyConversationId = "10149405";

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
