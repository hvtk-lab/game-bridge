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

    private static Func<SpecialRelationType, string> RoleFrom(IReadOnlyDictionary<string, string> catalog) =>
        role =>
        {
            var key = JournalEventFormatter.RelationKey(role);
            return catalog.GetValueOrDefault(key, key);
        };

    [Fact]
    public void FilterAndResolvePartnerNamesIncludePlayerAndExcludeUnacquaintedDefensively()
    {
        var selected = "hero_diaochan";
        var relationships = new[]
        {
            new SocialRelationship(
                new HeroRef(PlayerId, "Cao Cao"),
                new HeroRef(selected, "Diao Chan"),
                new RelationMetrics(Favor: 120),
                RelationLevel: RelationLevel.ACQUAINTED),
            new SocialRelationship(
                new HeroRef(selected, "Diao Chan"),
                new HeroRef("hero_lubu", ""),
                new RelationMetrics(Favor: 400, Respect: 300, Gratitude: 100, Approval: 100),
                SpecialRole: SpecialRelationType.SPOUSE),
            new SocialRelationship(
                new HeroRef("hero_wangyun", "Wang Yun Fallback"),
                new HeroRef(selected, "Diao Chan"),
                new RelationMetrics(Favor: 300, Respect: 200),
                SpecialRole: SpecialRelationType.FATHER),
            new SocialRelationship(
                new HeroRef("hero_stranger", "Stranger"),
                new HeroRef(selected, "Diao Chan"),
                new RelationMetrics(Favor: 10),
                RelationLevel: RelationLevel.UNACQUAINTED),
            new SocialRelationship(
                new HeroRef("hero_unknown_name", ""),
                new HeroRef(selected, "Diao Chan"),
                new RelationMetrics(Favor: 350),
                RelationLevel: RelationLevel.FRIEND),
        };

        var visibleConnections = LookupDetailFormatter.FilterVisibleConnections(relationships, selected);
        Assert.Equal(4, visibleConnections.Count);

        var names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["hero_lubu"] = "Lu Bu",
        };
        string? FindName(string id) => names.TryGetValue(id, out var name) ? name : null;

        Assert.Equal("Cao Cao", LookupDetailFormatter.ResolvePartnerName(visibleConnections[0], selected, FindName));
        Assert.Equal("Lu Bu", LookupDetailFormatter.ResolvePartnerName(visibleConnections[1], selected, FindName));
        Assert.Equal("Wang Yun Fallback", LookupDetailFormatter.ResolvePartnerName(visibleConnections[2], selected, FindName));
        Assert.Equal("hero_unknown_name", LookupDetailFormatter.ResolvePartnerName(visibleConnections[3], selected, FindName));
    }

    [Fact]
    public void RenderDetailShowsCrushConnectionsIncludingPlayerAndRecentEvents()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var role = RoleFrom(catalog);
        var selected = new HeroRef("hero_diaochan", "Diao Chan");
        var journal = new SocialJournal
        {
            IsCrush = true,
            Relationships = new[]
            {
                new SocialRelationship(
                    new HeroRef(PlayerId, "Cao Cao"),
                    new HeroRef("hero_diaochan", "Diao Chan"),
                    new RelationMetrics(Favor: 350),
                    RelationLevel: RelationLevel.FRIEND),
                new SocialRelationship(
                    new HeroRef("hero_diaochan", "Diao Chan"),
                    new HeroRef("hero_lubu", "Lu Bu"),
                    new RelationMetrics(Favor: 400, Respect: 300, Gratitude: 100, Approval: 100),
                    SpecialRole: SpecialRelationType.SPOUSE),
                new SocialRelationship(
                    new HeroRef("hero_diaochan", "Diao Chan"),
                    new HeroRef("hero_guanyu", "Guan Yu"),
                    new RelationMetrics(Favor: 200, Respect: 150),
                    RelationLevel: RelationLevel.FRIEND),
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
            role,
            text,
            e => $"{e.Date.Month:00}/{e.Date.Day:00}/{e.Date.Year} · {e.Description}");

        Assert.Contains("Diao Chan  ·  Crush", rendered);
        Assert.DoesNotContain(catalog["lookup.withPlayer"], rendered);
        Assert.DoesNotContain(catalog["noMetrics"], rendered);
        Assert.Contains("Known NPC Connections\nCao Cao — Friend (350)\nLu Bu — Spouse (900)\nGuan Yu — Friend (350)", rendered);
        Assert.Contains("Recent events\n04/02/190 · Diao Chan and Guan Yu talked.\n03/28/190 · Diao Chan and Lu Bu married.", rendered);
    }

    [Fact]
    public void RenderDetailHandlesSelfEmptyConnectionsAndOverflowCap()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var role = RoleFrom(catalog);

        var selfRendered = LookupDetailFormatter.RenderDetail(
            new HeroRef(PlayerId, "Cao Cao"),
            PlayerId,
            isCrush: false,
            new SocialJournal(),
            status: null,
            _ => null,
            role,
            text,
            e => e.Description);

        Assert.DoesNotContain(catalog["lookup.withPlayer"], selfRendered);
        Assert.DoesNotContain(catalog["lookup.self"], selfRendered);
        Assert.DoesNotContain(catalog["noMetrics"], selfRendered);
        Assert.Contains("Known NPC Connections\nNo known connections yet.", selfRendered);

        var manyConnections = Enumerable.Range(1, 9)
            .Select(i => new SocialRelationship(
                new HeroRef("hero_diaochan", "Diao Chan"),
                new HeroRef($"npc_{i}", $"Officer {i}"),
                new RelationMetrics(Favor: 300 + i),
                RelationLevel: RelationLevel.FRIEND))
            .ToArray();

        var cappedRendered = LookupDetailFormatter.RenderDetail(
            new HeroRef("hero_diaochan", "Diao Chan"),
            PlayerId,
            isCrush: false,
            new SocialJournal { Relationships = manyConnections },
            status: null,
            _ => null,
            role,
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
        var role = RoleFrom(catalog);

        var loadingRendered = LookupDetailFormatter.RenderDetail(
            new HeroRef("hero_diaochan", "Diao Chan"),
            PlayerId,
            isCrush: false,
            data: null,
            status: catalog["loading"],
            _ => null,
            role,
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
            var role = RoleFrom(catalog);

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
                            new RelationMetrics(Favor: 300),
                            RelationLevel: RelationLevel.FRIEND))
                        .ToArray(),
                },
                status: null,
                _ => null,
                role,
                text,
                e => e.Description);

            Assert.DoesNotContain(catalog["lookup.withPlayer"], rendered);
            Assert.Contains(catalog["lookup.npcConnections"], rendered);
            Assert.Contains(string.Format(culture, catalog["lookup.moreNpcConnections"], 1), rendered);
            Assert.False(string.IsNullOrWhiteSpace(role(SpecialRelationType.BELOVED)));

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
                            new RelationMetrics(Favor: -310),
                            RelationLevel: RelationLevel.ANTAGONISTIC),
                        new SocialRelationship(
                            new HeroRef("hero_caocao_npc", "Cao Cao"),
                            new HeroRef("hero_huangzu", "Huang Zu"),
                            new RelationMetrics(Favor: -950),
                            RelationLevel: RelationLevel.BLOOD_FEUD),
                    },
                },
                status: null,
                _ => null,
                role,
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
    [InlineData(RelationLevel.BITTER_ENEMIES, -4, "Bitter Enemies")]
    [InlineData(RelationLevel.MORTAL_ENEMIES, -5, "Mortal Enemies")]
    [InlineData(RelationLevel.BLOOD_FEUD, -6, "Blood Feud")]
    public void FormatNpcConnectionLineUsesExtendedNegativeLevelsWithoutClamping(
        RelationLevel relationLevel, int expectedTier, string expectedLabel)
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var role = RoleFrom(catalog);
        var target = new HeroRef("hero_target", "Huang Zu");

        var npcLine = LookupDetailFormatter.FormatNpcConnectionLine(
            new SocialRelationship(
                target,
                new HeroRef("hero_sunce", "Sun Ce"),
                new RelationMetrics(Favor: -950),
                RelationLevel: relationLevel),
            target.HeroId,
            _ => null,
            role,
            text);
        Assert.Contains($"{expectedLabel} ({expectedTier})", npcLine);
    }

    [Fact]
    public void FormatsKinshipKindUnderFamilyToneAndFilterWhenSpecialRoleIsNull()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var role = RoleFrom(catalog);
        var rel = new SocialRelationship(
            new HeroRef("WJ10001", "Cao Cao"),
            new HeroRef("WJ10031", "Cao Ren"),
            new RelationMetrics(Favor: 450),
            RelationLevel: RelationLevel.FRIEND,
            KinshipKind: KinshipKind.CLANMATE);

        Assert.Equal(ConnectionTone.Family, LookupDetailFormatter.ClassifyConnection(rel));
        Assert.True(LookupDetailFormatter.MatchesFilter(rel, ConnectionFilter.Family));
        Assert.Equal("Clanmate", LookupDetailFormatter.FormatRelationColumn(rel, role, text));
        Assert.Contains("Clanmate", LookupDetailFormatter.FormatNpcConnectionLine(rel, "WJ10001", _ => null, role, text));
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
    public void RenderDetailFormatsNegativeConnectionsIncludingPlayer()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var role = RoleFrom(catalog);

        var caoCao = new HeroRef("hero_caocao_npc", "Cao Cao");
        var caoJournal = new SocialJournal
        {
            Relationships = new[]
            {
                new SocialRelationship(
                    new HeroRef(PlayerId, "Player"),
                    caoCao,
                    new RelationMetrics(Favor: -193),
                    RelationLevel: RelationLevel.GRUDGE),
                new SocialRelationship(
                    caoCao,
                    new HeroRef("hero_dongzhuo", "Dong Zhuo"),
                    new RelationMetrics(Favor: -310),
                    RelationLevel: RelationLevel.ANTAGONISTIC),
                new SocialRelationship(
                    caoCao,
                    new HeroRef("hero_xiahoudun", "Xiahou Dun"),
                    new RelationMetrics(Favor: 0),
                    RelationLevel: RelationLevel.UNACQUAINTED),
            },
        };

        var caoRendered = LookupDetailFormatter.RenderDetail(
            caoCao,
            PlayerId,
            isCrush: false,
            caoJournal,
            status: null,
            _ => null,
            role,
            text,
            e => e.Description);

        Assert.DoesNotContain(catalog["lookup.withPlayer"], caoRendered);
        Assert.Contains("Player — Hostile · Grudge (-2) (-193)", caoRendered);
        Assert.Contains("Dong Zhuo — Hostile · Antagonistic (-3) (-310)", caoRendered);
        Assert.DoesNotContain("Xiahou Dun", caoRendered);
    }

    [Fact]
    public void ClassifyFilterCountAndFormatColumnsSupportLookupTableRework()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));
        var role = RoleFrom(catalog);

        var sunCe = new HeroRef("hero_sunce", "Sun Ce");
        var connections = new[]
        {
            new SocialRelationship(sunCe, new HeroRef("hero_huangzu", "Huang Zu"), new RelationMetrics(Favor: -950), RelationLevel: RelationLevel.BLOOD_FEUD),
            new SocialRelationship(sunCe, new HeroRef("hero_zhouyu", "Zhou Yu"), new RelationMetrics(Favor: 1200), SpecialRole: SpecialRelationType.SWORN_BOND, RelationLevel: RelationLevel.BONDED),
            new SocialRelationship(sunCe, new HeroRef("hero_daqiao", "Da Qiao"), new RelationMetrics(Favor: 1000), SpecialRole: SpecialRelationType.SPOUSE, RelationLevel: RelationLevel.BONDED),
            new SocialRelationship(sunCe, new HeroRef("hero_sunquan", "Sun Quan"), new RelationMetrics(Favor: 0), SpecialRole: SpecialRelationType.BROTHER),
            new SocialRelationship(sunCe, new HeroRef("hero_taishici", "Taishi Ci"), new RelationMetrics(Favor: 350), RelationLevel: RelationLevel.FRIEND),
        };

        Assert.Equal(ConnectionTone.Hostile, LookupDetailFormatter.ClassifyConnection(connections[0]));
        Assert.Equal(ConnectionTone.Bond, LookupDetailFormatter.ClassifyConnection(connections[1]));
        Assert.Equal(ConnectionTone.Romance, LookupDetailFormatter.ClassifyConnection(connections[2]));
        Assert.Equal(ConnectionTone.Family, LookupDetailFormatter.ClassifyConnection(connections[3]));
        Assert.Equal(ConnectionTone.Friendly, LookupDetailFormatter.ClassifyConnection(connections[4]));

        var counts = LookupDetailFormatter.CountConnections(connections);
        Assert.Equal(new ConnectionCounts(Total: 5, Bonds: 2, Family: 1, Hostile: 1), counts);

        Assert.Single(LookupDetailFormatter.FilterConnections(connections, ConnectionFilter.Hostile));
        Assert.Equal(2, LookupDetailFormatter.FilterConnections(connections, ConnectionFilter.Bonds).Count);
        Assert.Single(LookupDetailFormatter.FilterConnections(connections, ConnectionFilter.Family));
        Assert.Equal(5, LookupDetailFormatter.FilterConnections(connections, ConnectionFilter.All).Count);

        Assert.Equal("Hostile · Blood Feud (-6)", LookupDetailFormatter.FormatRelationColumn(connections[0], role, text));
        Assert.Equal("Sworn sibling", LookupDetailFormatter.FormatRelationColumn(connections[1], role, text));
        Assert.Equal("Brother", LookupDetailFormatter.FormatRelationColumn(connections[3], role, text));
        Assert.Equal("Friend", LookupDetailFormatter.FormatRelationColumn(connections[4], role, text));
        Assert.Equal("Father", role(SpecialRelationType.FATHER));
        Assert.Equal("Mother", role(SpecialRelationType.MOTHER));
        Assert.Equal("Child", role(SpecialRelationType.CHILD));
        Assert.Equal("Sister", role(SpecialRelationType.SISTER));
        Assert.Equal("-950", LookupDetailFormatter.FormatScoreColumn(connections[0].Metrics));
        Assert.Equal("+1200", LookupDetailFormatter.FormatScoreColumn(connections[1].Metrics));
        Assert.Equal("0", LookupDetailFormatter.FormatScoreColumn(connections[3].Metrics));
    }
}
