using Hvtk.Bridge.Tests.Architecture;
using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Formatting;
using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Hvtk.Bridge.Tests.SocialUi;

public sealed class LookupDetailFormatterTests
{
    private const string PlayerId = "hero_caocao";

    private static Dictionary<string, string> LoadLocale(string code)
    {
        var path = Path.Combine(ProjectDependencyTests.SourceRoot, "Hvtk.Social.UI", "Locales", $"{code}.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!;
    }

    private static Func<string, object[], string> TextFrom(IReadOnlyDictionary<string, string> catalog, CultureInfo culture) =>
        (key, args) => string.Format(culture, catalog[key], args);

    private static Func<HeroRelationType, string> RelationFrom(IReadOnlyDictionary<string, string> catalog) =>
        type =>
        {
            var key = type == HeroRelationType.CHILD ? nameof(HeroRelationType.PARENT) : type.ToString();
            return catalog.GetValueOrDefault(key, key);
        };

    [Fact]
    public void FilterAndResolvePartnerNamesExcludePlayerAndStrangerDefensively()
    {
        var selected = "hero_diaochan";
        var relationships = new[]
        {
            new SocialRelationship(
                new HeroRef(PlayerId, "Cao Cao"),
                new HeroRef(selected, "Diao Chan"),
                HeroRelationType.ACQUAINTANCE,
                new RelationMetrics(Favor: 120)),
            new SocialRelationship(
                new HeroRef(selected, "Diao Chan"),
                new HeroRef("hero_lubu", ""),
                HeroRelationType.SPOUSE,
                new RelationMetrics(Favor: 400, Respect: 300, Gratitude: 100, Approval: 100)),
            new SocialRelationship(
                new HeroRef("hero_wangyun", "Wang Yun Fallback"),
                new HeroRef(selected, "Diao Chan"),
                HeroRelationType.PARENT,
                new RelationMetrics(Favor: 300, Respect: 200)),
            new SocialRelationship(
                new HeroRef("hero_stranger", "Stranger"),
                new HeroRef(selected, "Diao Chan"),
                HeroRelationType.STRANGER,
                new RelationMetrics(Favor: 10)),
            new SocialRelationship(
                new HeroRef("hero_unknown_name", ""),
                new HeroRef(selected, "Diao Chan"),
                HeroRelationType.FRIEND,
                new RelationMetrics(Favor: 350)),
        };

        var npcConnections = LookupDetailFormatter.FilterNpcConnections(relationships, PlayerId, selected);
        Assert.Equal(3, npcConnections.Count);

        var names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["hero_lubu"] = "Lu Bu",
        };
        string? FindName(string id) => names.TryGetValue(id, out var name) ? name : null;

        Assert.Equal("Lu Bu", LookupDetailFormatter.ResolvePartnerName(npcConnections[0], selected, FindName));
        Assert.Equal("Wang Yun Fallback", LookupDetailFormatter.ResolvePartnerName(npcConnections[1], selected, FindName));
        Assert.Equal("hero_unknown_name", LookupDetailFormatter.ResolvePartnerName(npcConnections[2], selected, FindName));
    }

    [Fact]
    public void RenderDetailShowsCrushNpcConnectionsAndRecentEventsWithoutPlayerSection()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var relation = RelationFrom(catalog);
        var selected = new HeroRef("hero_diaochan", "Diao Chan");
        var journal = new SocialJournal
        {
            IsCrush = true,
            Relationships = new[]
            {
                new SocialRelationship(
                    new HeroRef(PlayerId, "Cao Cao"),
                    new HeroRef("hero_diaochan", "Diao Chan"),
                    HeroRelationType.FRIEND,
                    new RelationMetrics(Favor: 350)),
                new SocialRelationship(
                    new HeroRef("hero_diaochan", "Diao Chan"),
                    new HeroRef("hero_lubu", "Lu Bu"),
                    HeroRelationType.SPOUSE,
                    new RelationMetrics(Favor: 400, Respect: 300, Gratitude: 100, Approval: 100)),
                new SocialRelationship(
                    new HeroRef("hero_diaochan", "Diao Chan"),
                    new HeroRef("hero_guanyu", "Guan Yu"),
                    HeroRelationType.FRIEND,
                    new RelationMetrics(Favor: 200, Respect: 150)),
            },
            RecentEvents = new[]
            {
                new SocialEvent(1, new GameDate(190, 4, 2), "SOCIAL", "Diao Chan and Guan Yu talked."),
                new SocialEvent(2, new GameDate(190, 3, 28), "SOCIAL", "Diao Chan and Lu Bu married."),
            },
        };

        var rendered = LookupDetailFormatter.RenderDetail(
            selected,
            PlayerId,
            isCrush: true,
            journal,
            status: null,
            _ => null,
            relation,
            text,
            e => $"{e.Date.Month:00}/{e.Date.Day:00}/{e.Date.Year} · {e.Description}");

        Assert.Contains("Diao Chan  ·  Crush", rendered);
        Assert.DoesNotContain(catalog["lookup.withPlayer"], rendered);
        Assert.DoesNotContain("Cao Cao", rendered);
        Assert.DoesNotContain(catalog["noMetrics"], rendered);
        Assert.Contains("Known NPC Connections\nLu Bu — Spouse (900)\nGuan Yu — Friend (350)", rendered);
        Assert.Contains("Recent events\n04/02/190 · Diao Chan and Guan Yu talked.\n03/28/190 · Diao Chan and Lu Bu married.", rendered);
    }

    [Fact]
    public void RenderDetailHandlesSelfEmptyConnectionsAndOverflowCap()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var relation = RelationFrom(catalog);

        var selfRendered = LookupDetailFormatter.RenderDetail(
            new HeroRef(PlayerId, "Cao Cao"),
            PlayerId,
            isCrush: false,
            new SocialJournal(),
            status: null,
            _ => null,
            relation,
            text,
            e => e.Description);

        Assert.DoesNotContain(catalog["lookup.withPlayer"], selfRendered);
        Assert.DoesNotContain(catalog["lookup.self"], selfRendered);
        Assert.DoesNotContain(catalog["noMetrics"], selfRendered);
        Assert.Contains("Known NPC Connections\nNo known NPC connections yet.", selfRendered);

        var manyConnections = Enumerable.Range(1, 9)
            .Select(i => new SocialRelationship(
                new HeroRef("hero_diaochan", "Diao Chan"),
                new HeroRef($"npc_{i}", $"Officer {i}"),
                HeroRelationType.FRIEND,
                new RelationMetrics(Favor: 300 + i)))
            .ToArray();

        var cappedRendered = LookupDetailFormatter.RenderDetail(
            new HeroRef("hero_diaochan", "Diao Chan"),
            PlayerId,
            isCrush: false,
            new SocialJournal { Relationships = manyConnections },
            status: null,
            _ => null,
            relation,
            text,
            e => e.Description);

        Assert.Contains("Officer 6 — Friend (306)", cappedRendered);
        Assert.DoesNotContain("Officer 7 — Friend (307)", cappedRendered);
        Assert.Contains("... and 3 more", cappedRendered);
    }

    [Fact]
    public void RenderDetailShowsStatusAndOmitsNpcConnectionsWhileLoading()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var relation = RelationFrom(catalog);

        var loadingRendered = LookupDetailFormatter.RenderDetail(
            new HeroRef("hero_diaochan", "Diao Chan"),
            PlayerId,
            isCrush: false,
            data: null,
            status: catalog["loading"],
            _ => null,
            relation,
            text,
            e => e.Description);

        Assert.Contains("Diao Chan\n\nLoading…", loadingRendered);
        Assert.DoesNotContain(catalog["lookup.withPlayer"], loadingRendered);
        Assert.DoesNotContain(catalog["lookup.npcConnections"], loadingRendered);
    }

    [Fact]
    public void AllSixLocaleCatalogsContainMatchingLookupKeysAndValidFormatStrings()
    {
        var locales = new[] { "en", "vi", "ja", "ko", "zh-Hans", "zh-Hant" };
        var baseline = LoadLocale("en");

        foreach (var code in locales)
        {
            var catalog = LoadLocale(code);
            Assert.Equal(baseline.Keys.Order(), catalog.Keys.Order());

            var culture = CultureInfo.GetCultureInfo(code);
            var text = TextFrom(catalog, culture);
            var relation = RelationFrom(catalog);

            var rendered = LookupDetailFormatter.RenderDetail(
                new HeroRef("hero_diaochan", "Diao Chan"),
                PlayerId,
                isCrush: false,
                new SocialJournal
                {
                    Relationships = Enumerable.Range(1, 7)
                        .Select(i => new SocialRelationship(
                            new HeroRef("hero_diaochan", "Diao Chan"),
                            new HeroRef($"npc_{i}", $"NPC {i}"),
                            HeroRelationType.FRIEND,
                            new RelationMetrics(Favor: 300)))
                        .ToArray(),
                },
                status: null,
                _ => null,
                relation,
                text,
                e => e.Description);

            Assert.DoesNotContain(catalog["lookup.withPlayer"], rendered);
            Assert.Contains(catalog["lookup.npcConnections"], rendered);
            Assert.Contains(string.Format(culture, catalog["lookup.moreNpcConnections"], 1), rendered);
            Assert.False(string.IsNullOrWhiteSpace(relation(HeroRelationType.HOSTILE)));

            var hostileRendered = LookupDetailFormatter.RenderDetail(
                new HeroRef("hero_caocao_npc", "Cao Cao"),
                PlayerId,
                isCrush: false,
                new SocialJournal
                {
                    Relationships = new[]
                    {
                        new SocialRelationship(
                            new HeroRef("hero_caocao_npc", "Cao Cao"),
                            new HeroRef("hero_dongzhuo", "Dong Zhuo"),
                            HeroRelationType.HOSTILE,
                            new RelationMetrics(Favor: -310),
                            RelationLevel: "ANTAGONISTIC"),
                        new SocialRelationship(
                            new HeroRef("hero_caocao_npc", "Cao Cao"),
                            new HeroRef("hero_huangzu", "Huang Zu"),
                            HeroRelationType.HOSTILE,
                            new RelationMetrics(Favor: -950),
                            RelationLevel: "BLOOD_FEUD"),
                    },
                },
                status: null,
                _ => null,
                relation,
                text,
                e => e.Description);
            Assert.Contains(catalog["HOSTILE"], hostileRendered);
            Assert.Contains(catalog["level.-3"], hostileRendered);
            Assert.Contains(catalog["level.-6"], hostileRendered);

            foreach (var level in new[] { -6, -5, -4, 6, 7 })
                Assert.False(string.IsNullOrWhiteSpace(catalog[$"level.{level}"]));
        }
    }

    [Theory]
    [InlineData("BITTER_ENEMIES", -4, "Bitter Enemies")]
    [InlineData("MORTAL_ENEMIES", -5, "Mortal Enemies")]
    [InlineData("BLOOD_FEUD", -6, "Blood Feud")]
    public void FormatNpcConnectionLineUsesExtendedNegativeLevelsWithoutClamping(
        string relationLevel, int expectedTier, string expectedLabel)
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var relation = RelationFrom(catalog);
        var target = new HeroRef("hero_target", "Huang Zu");

        var npcLine = LookupDetailFormatter.FormatNpcConnectionLine(
            new SocialRelationship(
                target,
                new HeroRef("hero_sunce", "Sun Ce"),
                HeroRelationType.HOSTILE,
                new RelationMetrics(Favor: -950),
                RelationLevel: relationLevel),
            target.HeroId,
            _ => null,
            relation,
            text);
        Assert.Contains($"{expectedLabel} ({expectedTier})", npcLine);
    }

    [Theory]
    [InlineData(-500, -3)]
    [InlineData(-300, -3)]
    [InlineData(-299, -2)]
    [InlineData(-193, -2)]
    [InlineData(-160, -2)]
    [InlineData(-150, -2)]
    [InlineData(-149, -1)]
    [InlineData(-50, -1)]
    [InlineData(-1, -1)]
    [InlineData(0, 0)]
    [InlineData(99, 0)]
    [InlineData(100, 1)]
    [InlineData(300, 2)]
    [InlineData(600, 3)]
    [InlineData(1000, 4)]
    [InlineData(1300, 5)]
    public void PointsToLevelMapsPositiveAndNegativeTiersAccurately(int points, int expectedLevel)
    {
        Assert.Equal(expectedLevel, LookupDetailFormatter.PointsToLevel(points));
    }

    [Fact]
    public void RenderDetailFormatsNegativeNpcConnectionsWithoutPlayerSection()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var relation = RelationFrom(catalog);

        var caoCao = new HeroRef("hero_caocao_npc", "Cao Cao");
        var caoJournal = new SocialJournal
        {
            Relationships = new[]
            {
                new SocialRelationship(
                    new HeroRef(PlayerId, "Player"),
                    caoCao,
                    HeroRelationType.HOSTILE,
                    new RelationMetrics(Favor: -193),
                    RelationLevel: "GRUDGE"),
                new SocialRelationship(
                    caoCao,
                    new HeroRef("hero_dongzhuo", "Dong Zhuo"),
                    HeroRelationType.HOSTILE,
                    new RelationMetrics(Favor: -310),
                    RelationLevel: "ANTAGONISTIC"),
                new SocialRelationship(
                    caoCao,
                    new HeroRef("hero_xiahoudun", "Xiahou Dun"),
                    HeroRelationType.STRANGER,
                    new RelationMetrics(Favor: -40),
                    RelationLevel: "AT_ODDS"),
            },
        };

        var caoRendered = LookupDetailFormatter.RenderDetail(
            caoCao,
            PlayerId,
            isCrush: false,
            caoJournal,
            status: null,
            _ => null,
            relation,
            text,
            e => e.Description);

        Assert.DoesNotContain(catalog["lookup.withPlayer"], caoRendered);
        Assert.DoesNotContain("Grudge (-2)", caoRendered);
        Assert.Contains("Dong Zhuo — Hostile · Antagonistic (-3) (-310)", caoRendered);
        Assert.DoesNotContain("Xiahou Dun", caoRendered);
    }
}
