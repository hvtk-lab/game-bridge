using Hvtk.Bridge.Wire;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hvtk.Social.UI.Formatting;
using SocialSession = Hvtk.Bridge.Game.Lifecycle.SocialSession;

namespace Hvtk.Social.UI.Localization;

internal enum LanguageChoice { Auto, English, SimplifiedChinese, TraditionalChinese, Japanese, Korean, Vietnamese }

internal sealed class SocialLanguage
{
    private static readonly Regex Parameter = new(@"\{(?<name>[a-zA-Z]+)\}", RegexOptions.CultureInvariant);
    private readonly Dictionary<string, string> catalog;

    public SocialLanguage(LanguageChoice language)
    {
        Code = language switch
        {
            LanguageChoice.Vietnamese => "vi",
            LanguageChoice.SimplifiedChinese => "zh-Hans",
            LanguageChoice.TraditionalChinese => "zh-Hant",
            LanguageChoice.Japanese => "ja",
            LanguageChoice.Korean => "ko",
            _ => "en",
        };
        Culture = CultureInfo.GetCultureInfo(Code);
        using var stream = typeof(SocialLanguage).Assembly.GetManifestResourceStream($"Hvtk.Social.UI.Locales.{Code}.json")
            ?? throw new InvalidOperationException($"Missing Social UI translation catalog: {Code}");
        catalog = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? throw new InvalidOperationException($"Empty Social UI translation catalog: {Code}");
    }

    public string Code { get; }
    public CultureInfo Culture { get; }
    public string? TryText(string key) => catalog.TryGetValue(key, out var value) ? value : null;
    public string Text(string key, params object[] args) => string.Format(Culture, catalog[key], args);

    public string Relation(SpecialRelationType role)
    {
        var key = JournalEventFormatter.RelationKey(role);
        return catalog.GetValueOrDefault(key, key);
    }

    public static LanguageChoice GameLanguage() => SocialSession.CurrentGameLanguage switch
    {
        "zh-Hans" => LanguageChoice.SimplifiedChinese,
        "zh-Hant" => LanguageChoice.TraditionalChinese,
        "ja" => LanguageChoice.Japanese,
        "ko" => LanguageChoice.Korean,
        _ => LanguageChoice.English,
    };

    public static string ChoiceLabel(LanguageChoice choice) => choice switch
    {
        LanguageChoice.English => "English",
        LanguageChoice.SimplifiedChinese => "简体中文",
        LanguageChoice.TraditionalChinese => "繁體中文",
        LanguageChoice.Japanese => "日本語",
        LanguageChoice.Korean => "한국어",
        LanguageChoice.Vietnamese => "Tiếng Việt",
        _ => throw new ArgumentOutOfRangeException(nameof(choice)),
    };

    public string Render(
        LocalizedText? text, Func<string, string?> heroName, string fallback, Func<string, string?>? cityName = null)
    {
        if (text == null || !catalog.TryGetValue(text.TemplateKey, out var pattern))
            return fallback;
        if (Parameter.Matches(pattern).Any(match => !text.Params.ContainsKey(match.Groups["name"].Value)))
            return fallback;

        return Parameter.Replace(pattern, match =>
        {
            var key = match.Groups["name"].Value;
            var value = text.Params[key];
            if (value.HeroId is { } id && heroName(id) is { } name)
                return name;
            if (value.CityId is { } cityId && cityName?.Invoke(cityId) is { } localizedCity)
                return localizedCity;
            if (key == "mode" && catalog.TryGetValue($"mode.{value.Value}", out var mode))
                return mode;
            if (key == "level" && catalog.TryGetValue($"level.{value.Value}", out var levelLabel))
                return levelLabel;
            return value.FallbackName ?? value.Value ?? value.HeroId ?? value.CityId ?? value.FactionId ?? "";
        });
    }

    public string RenderPrompt(LocalizedText text, Func<string, string?> heroName) =>
        Render(text, heroName, SocialSession.Render(text));

    public string Date(GameDate date) => Code switch
    {
        "vi" => $"{date.Day:00}/{date.Month:00}/{date.Year}",
        "en" => $"{date.Month:00}/{date.Day:00}/{date.Year}",
        _ => $"{date.Year}/{date.Month:00}/{date.Day:00}",
    };
}
