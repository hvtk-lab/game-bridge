using System.Text.Json.Serialization;

namespace Hvtk.Bridge.Wire;

public sealed record GameDate(int Year, int Month, int Day)
{
    [JsonIgnore]
    public int GameDay => Year * 372 + (Month - 1) * 31 + Day;
}

public sealed record CampaignRef(string PlayerId, string ScenarioId, string PlayerName, int BirthYear, string? BranchId = null);

public sealed record HeroPair(string HeroA, string HeroB);

public enum NotificationImportance { MIN, LOW, DEFAULT, HIGH }
