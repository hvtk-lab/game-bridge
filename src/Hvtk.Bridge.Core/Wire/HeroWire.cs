namespace Hvtk.Bridge.Wire;

public sealed record HeroRef(string HeroId, string Name, string? FactionId = null);

public enum HeroGender { UNKNOWN, MALE, FEMALE }

public sealed record HeroStats(int Leadership = 50, int Valor = 50, int Intelligence = 50, int Politics = 50, int Charm = 50, int Will = 50);

public sealed record HeroSnapshot
{
    public string HeroId { get; init; } = "";
    public string Name { get; init; } = "";
    public string? FactionId { get; init; }
    public string? CityId { get; init; }
    public string? ProvinceId { get; init; }
    public RelationMetrics NativePlayerMetrics { get; init; } = new();
    public HeroRelationType PlayerRelation { get; init; }
    public HeroGender Gender { get; init; }
    public int? Age { get; init; }
    public IReadOnlyList<string> Traits { get; init; } = Array.Empty<string>();
    public HeroStats Stats { get; init; } = new();
    public bool IsCivil { get; init; }
    public int Merit { get; init; }
    public IReadOnlyDictionary<string, HeroRelationType> NativeRelations { get; init; } = new Dictionary<string, HeroRelationType>();
    public IReadOnlyDictionary<string, int> HistoricalAffinity { get; init; } = new Dictionary<string, int>();
    public bool IsPlayerCrush { get; init; }
    /// <summary>Directional native observations for this hero; null when no source could be read.</summary>
    public NativeSocialSnapshot? NativeSocial { get; init; }
}
