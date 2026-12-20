namespace Hvtk.Bridge.Wire;

public sealed record LocalizedParam(
    string Type, string? Value = null, string? HeroId = null, string? CityId = null,
    string? FactionId = null, string? FallbackName = null);

public sealed record LocalizedText
{
    public string TemplateKey { get; init; } = "";
    public IReadOnlyDictionary<string, LocalizedParam> Params { get; init; } = new Dictionary<string, LocalizedParam>();
    public string? FallbackText { get; init; }
}
