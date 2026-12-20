using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Runtime;

internal sealed record HeroMetadata(
    string Name,
    int BirthYear,
    HeroGender Gender,
    HeroStats Stats,
    bool IsCivil,
    IReadOnlyDictionary<string, HeroRelationType> Relations,
    IReadOnlyDictionary<string, int> HistoricalAffinity);

internal sealed class GameMetadata
{
    public Dictionary<string, HeroMetadata> Heroes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> Provinces { get; } = new(StringComparer.Ordinal);
}
