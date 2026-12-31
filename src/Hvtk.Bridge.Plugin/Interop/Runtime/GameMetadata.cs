using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Runtime;

/// <summary>
/// Scenario-metadata family role of a partner toward the owning hero.
/// Bridge-internal input to special-relations normalization; the wire map
/// carries the single resolved <c>SpecialRelationType</c> per partner.
/// </summary>
internal enum FamilyRole { FATHER, MOTHER, CHILD, BROTHER, SISTER }

internal sealed record HeroMetadata(
    string Name,
    int BirthYear,
    HeroGender Gender,
    HeroStats Stats,
    bool IsCivil,
    IReadOnlyDictionary<string, SpecialRelationType> Relations,
    IReadOnlyDictionary<string, int> HistoricalAffinity,
    IReadOnlyDictionary<string, IReadOnlyList<FamilyRole>>? FamilyRoles,
    IReadOnlyList<string> FamilySiblingIds,
    NativeFamilySnapshot ScenarioFamily);

internal sealed class GameMetadata
{
    public Dictionary<string, HeroMetadata> Heroes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> Provinces { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, NativeClanSnapshot> ScenarioClans { get; } = new(StringComparer.Ordinal);
    public bool ScenarioClansComplete { get; set; }
    public string? HeroCatalogueSha256 { get; set; }
    public string? StoryHeroCatalogueSha256 { get; set; }
    public string? GentryCatalogueSha256 { get; set; }
}
