using Hvtk.Bridge.Tests.Architecture;
using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Formatting;
using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Hvtk.Bridge.Tests.SocialUi;

public sealed class JournalEventFormatterTests
{
    private static readonly string[] ExpectedReasonCodes =
    {
        "SOCIAL_INTERACTION",
        "SOCIAL_CONFLICT",
        "BATTLE_COMRADE",
        "SWORN_FORMED",
        "SWORN_ACCEPTED",
        "SWORN_DECLINED",
        "CONFESSION_FORMED",
        "CONFESSION_ACCEPTED",
        "CONFESSION_DECLINED",
        "MARRIAGE_FORMED",
        "MARRIAGE_ACCEPTED",
        "MARRIAGE_DECLINED",
        "RIVAL_LET_DECIDE",
        "RIVAL_CONTEST_WON",
        "RIVAL_CONTEST_LOST",
        "RIVAL_BLESSED",
        "RIVAL_REJECTED",
    };

    private static Dictionary<string, string> LoadLocale(string code)
    {
        var path = Path.Combine(ProjectDependencyTests.SourceRoot, "Hvtk.Social.UI", "Locales", $"{code}.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!;
    }

    private static Func<string, string?> TryFrom(IReadOnlyDictionary<string, string> catalog) =>
        key => catalog.TryGetValue(key, out var value) ? value : null;

    private static Func<string, object[], string> FormatFrom(IReadOnlyDictionary<string, string> catalog, CultureInfo culture) =>
        (key, args) => string.Format(culture, catalog[key], args);

    [Fact]
    public void FormatReasonLabelUsesLocaleAndFormatsUnknownCodesAsTitleCase()
    {
        var en = LoadLocale("en");
        var tryText = TryFrom(en);

        Assert.Null(JournalEventFormatter.FormatReasonLabel(null, tryText));
        Assert.Null(JournalEventFormatter.FormatReasonLabel("   ", tryText));
        Assert.Equal("Sworn Brotherhood", JournalEventFormatter.FormatReasonLabel("SWORN_FORMED", tryText));
        Assert.Equal("Friend Stage Reached", JournalEventFormatter.FormatReasonLabel("FRIEND_STAGE_REACHED", tryText));
    }

    [Fact]
    public void FormatCompactAndJournalEntriesRenderPrimaryReasonAndOptionalDetails()
    {
        var en = LoadLocale("en");
        var tryText = TryFrom(en);
        var formatText = FormatFrom(en, CultureInfo.GetCultureInfo("en"));

        var legacy = new SocialEvent(1, new GameDate(190, 3, 15), "SOCIAL", "Liu Bei and Guan Yu talked.");
        Assert.Equal(
            "03/15/190  ·  Liu Bei and Guan Yu talked.",
            JournalEventFormatter.FormatCompactEventLine(legacy, "03/15/190", legacy.Description, tryText));
        Assert.Equal(
            "03/15/190  ·  Liu Bei and Guan Yu talked.",
            JournalEventFormatter.FormatJournalEntry(legacy, "03/15/190", legacy.Description, tryText, formatText));

        var rivalContest = new SocialEvent(
            2,
            new GameDate(190, 4, 2),
            "ROMANCE",
            "Defeated Lu Bu in duel for Diao Chan.",
            PrimaryReason: new SocialReason("RIVAL_CONTEST_WON"),
            ReasonDetails: new[]
            {
                new SocialReason("MODE", new Dictionary<string, string> { ["value"] = "duel" }),
                new SocialReason("SCORES", new Dictionary<string, string> { ["value"] = "410:360" }),
                new SocialReason("CUSTOM", new Dictionary<string, string> { ["value"] = "tag" })
            });

        var compact = JournalEventFormatter.FormatCompactEventLine(rivalContest, "04/02/190", rivalContest.Description, tryText);
        Assert.Equal("04/02/190  ·  [Rival Contest Won]  Defeated Lu Bu in duel for Diao Chan.", compact);
        Assert.DoesNotContain('\n', compact);

        var journal = JournalEventFormatter.FormatJournalEntry(rivalContest, "04/02/190", rivalContest.Description, tryText, formatText);
        Assert.Equal(
            "04/02/190  ·  [Rival Contest Won]  Defeated Lu Bu in duel for Diao Chan.\n    Details: Mode: duel  ·  Scores 410:360  ·  custom=tag",
            journal);
    }

    [Theory]
    [InlineData("city_123", "Xiapi")]
    [InlineData("unknown_city", "unknown_city")]
    [InlineData("Xia Pi", "Xia Pi")]
    public void JournalRendersStoredCityValuesWithLookupAndFallback(string storedValue, string expected)
    {
        var en = LoadLocale("en");
        var entry = new SocialEvent(
            1, new GameDate(190, 3, 15), "SOCIAL", "Two officers met.",
            ReasonDetails: new[]
            {
                new SocialReason("CITY", new Dictionary<string, string> { ["value"] = storedValue })
            });

        var rendered = JournalEventFormatter.FormatJournalEntry(
            entry, "03/15/190", entry.Description, TryFrom(en), FormatFrom(en, CultureInfo.GetCultureInfo("en")),
            id => id == "city_123" ? "Xiapi" : null);

        Assert.Contains($"City: {expected}", rendered);
    }

    [Fact]
    public void BattleSideDetailsResolveLocalizedHeroNamesAndFormatTroops()
    {
        var en = LoadLocale("en");
        var tryText = TryFrom(en);
        var formatText = FormatFrom(en, CultureInfo.GetCultureInfo("en"));
        var victors = new SocialReason("VICTORS", new Dictionary<string, string>
        {
            ["ids"] = "WJ10377,WJ10171",
            ["value"] = "Fallback A, Fallback B",
            ["troops"] = "29104->22053",
        });
        var defeated = new SocialReason("DEFEATED", new Dictionary<string, string>
        {
            ["ids"] = "WJ10060",
            ["value"] = "Cao Cao",
        });

        var renderedVictors = JournalEventFormatter.FormatReasonDetail(
            victors, tryText, formatText, null,
            id => id switch { "WJ10377" => "Gongsun Zan", "WJ10171" => "Zhao Yun", _ => null });
        var renderedDefeated = JournalEventFormatter.FormatReasonDetail(
            defeated, tryText, formatText, null, _ => null);

        Assert.Equal("Victors (29,104 → 22,053): Gongsun Zan, Zhao Yun", renderedVictors);
        Assert.Equal("Defeated: WJ10060", renderedDefeated);
    }

    [Fact]
    public void AllSixLocalesHaveEveryReasonAndDetailKeyWithoutJournalPrefixCollisions()
    {
        var locales = new[] { "en", "vi", "ja", "ko", "zh-Hans", "zh-Hant" };
        var en = LoadLocale("en");

        foreach (var code in locales)
        {
            var catalog = LoadLocale(code);
            foreach (var role in Enum.GetValues<SpecialRelationType>())
                Assert.Contains(JournalEventFormatter.RelationKey(role), catalog.Keys);
            Assert.Equal(en.Keys.Order(), catalog.Keys.Order());

            var tryText = TryFrom(catalog);
            var formatText = FormatFrom(catalog, CultureInfo.GetCultureInfo(code));

            foreach (var reasonCode in ExpectedReasonCodes)
            {
                Assert.True(catalog.ContainsKey($"reason.{reasonCode}"), $"{code} missing reason.{reasonCode}");
                Assert.False(string.IsNullOrWhiteSpace(catalog[$"reason.{reasonCode}"]));
            }

            var sample = new SocialEvent(
                10,
                new GameDate(190, 5, 1),
                "ROMANCE",
                "Sample",
                PrimaryReason: new SocialReason("RIVAL_LET_DECIDE"),
                ReasonDetails: new[]
                {
                    new SocialReason("WINNER", new Dictionary<string, string> { ["value"] = "player" }),
                    new SocialReason("SCORES", new Dictionary<string, string> { ["value"] = "900:850" }),
                    new SocialReason("OUTCOME", new Dictionary<string, string> { ["value"] = "won" }),
                    new SocialReason("STAGE", new Dictionary<string, string> { ["value"] = "marriage" }),
                    new SocialReason("CITY", new Dictionary<string, string> { ["value"] = "Xiapi" })
                });

            var rendered = JournalEventFormatter.FormatJournalEntry(sample, "190/05/01", sample.Description, tryText, formatText);
            Assert.Contains(catalog["reason.RIVAL_LET_DECIDE"], rendered);
            Assert.Contains(catalog["detailValue.winner.player"], rendered);
            Assert.Contains(catalog["detailValue.outcome.won"], rendered);
            Assert.Contains(catalog["detailValue.stage.marriage"], rendered);
        }
    }

    [Theory]
    [InlineData("ACQUAINTED", "Acquaintance")]
    [InlineData("FRIEND", "Friend")]
    [InlineData("HOSTILE", "Hostile")]
    [InlineData("STRANGER", "Stranger")]
    [InlineData("SWORN_BOND", "Sworn sibling")]
    [InlineData("BELOVED", "Beloved")]
    [InlineData("GOOD_FRIEND", "Close Friend")]
    public void StageDetailLocalizesFriendshipLevelsAndSpecialRoles(string stageValue, string expected)
    {
        var en = LoadLocale("en");
        var entry = new SocialEvent(
            1, new GameDate(190, 3, 15), "SOCIAL", "Relation changed.",
            ReasonDetails: new[]
            {
                new SocialReason("STAGE", new Dictionary<string, string> { ["value"] = stageValue })
            });

        var rendered = JournalEventFormatter.FormatJournalEntry(
            entry, "03/15/190", entry.Description, TryFrom(en), FormatFrom(en, CultureInfo.GetCultureInfo("en")));

        Assert.Contains($"Stage: {expected}", rendered);
    }
}
