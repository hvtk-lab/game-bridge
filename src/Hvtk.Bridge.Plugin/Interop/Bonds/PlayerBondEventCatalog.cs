using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

public static class PlayerBondEventCatalog
{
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

    public static readonly IReadOnlyList<string> MarrySkipCeremonyEventIds = new[]
    {
        "1898605", "1898005", "1905005", "1033408", "1908905", "1135808", "3341302",
        "2205905", "2206005", "2206105", "2206205", "2206305", "2206405",
        "1905805", "1905905", "1906005", "1906105",
    };

    public static HeroRelationType Normalize(HeroRelationType relationType) =>
        relationType == HeroRelationType.SWORN_BOND ? HeroRelationType.SWORN_SIBLING : relationType;

    public static IReadOnlyList<string> SelectEventIds(
        HeroRelationType relationType,
        bool npcHasSpouse,
        bool skipWeddingCeremony) =>
        Normalize(relationType) switch
        {
            HeroRelationType.SWORN_SIBLING => SwornEventIds,
            HeroRelationType.LOVER => npcHasSpouse ? ConfessMarriedEventIds : ConfessUnmarriedEventIds,
            HeroRelationType.SPOUSE => skipWeddingCeremony ? MarrySkipCeremonyEventIds : MarryMissionEventIds,
            _ => Array.Empty<string>(),
        };
}
