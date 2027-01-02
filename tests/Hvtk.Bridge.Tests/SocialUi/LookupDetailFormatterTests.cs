using Hvtk.Bridge.Tests.Architecture;
using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Formatting;
using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Hvtk.Bridge.Tests.SocialUi;

public sealed class LookupDetailFormatterTests
{
    private static readonly string[] AllLocales = { "en", "vi", "zh-Hans", "zh-Hant", "ja", "ko" };

    private static Dictionary<string, string> LoadLocale(string code)
    {
        var path = Path.Combine(ProjectDependencyTests.SourceRoot, "Hvtk.Social.UI", "Locales", $"{code}.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!;
    }

    private static Func<string, object[], string> TextFrom(IReadOnlyDictionary<string, string> catalog, CultureInfo culture) =>
        (key, args) => string.Format(culture, catalog[key], args);

    [Fact]
    public void AllSixLocalesHaveIdenticalLookupKeys()
    {
        var english = LoadLocale("en");
        foreach (var code in AllLocales.Skip(1))
        {
            var other = LoadLocale(code);
            var missing = english.Keys.Except(other.Keys).ToArray();
            var extra = other.Keys.Except(english.Keys).ToArray();
            Assert.True(missing.Length == 0, $"Locale '{code}' missing keys: {string.Join(", ", missing)}");
            Assert.True(extra.Length == 0, $"Locale '{code}' has unexpected keys: {string.Join(", ", extra)}");
        }
    }

    [Fact]
    public void FormatsUnscoredEmDashDistinctFromMeasuredZero()
    {
        Assert.Equal("—", LookupDetailFormatter.FormatScoreColumn(null));
        Assert.Equal("0", LookupDetailFormatter.FormatScoreColumn(new SocialLookupScore(new RelationMetrics())));
        Assert.Equal("+350", LookupDetailFormatter.FormatScoreColumn(new SocialLookupScore(new RelationMetrics(Favor: 350))));
        Assert.Equal("-210", LookupDetailFormatter.FormatScoreColumn(new SocialLookupScore(new RelationMetrics(Favor: -210))));
    }

    [Fact]
    public void FiltersAndCountsMultiRoleRowsOnceInAllAndAcrossMatchingFilters()
    {
        var rows = new[]
        {
            new SocialLookupRow(
                new HeroRef("hero_xiah", "Xiahou Yuan"),
                LookupPartnerStatus.ACTIVE,
                Score: null,
                Filters: new[] { LookupFilter.HOUSEHOLD },
                Facts: new[]
                {
                    new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.BorrowedRetainer, FamilyEvidenceSource.LIVE),
                    new LookupFact(LookupFactCategory.CLAN, LookupFactCode.ClanAffiliation, FamilyEvidenceSource.LIVE, ClanId: "GI_XIAHOU"),
                }),
            new SocialLookupRow(
                new HeroRef("hero_kin", "Cao Ren"),
                LookupPartnerStatus.ACTIVE,
                Score: new SocialLookupScore(new RelationMetrics(Favor: -200), RelationLevel: RelationLevel.GRUDGE),
                Filters: new[] { LookupFilter.BONDS, LookupFilter.FAMILY, LookupFilter.CLAN, LookupFilter.HOSTILE },
                Facts: new[]
                {
                    new LookupFact(LookupFactCategory.BOND, LookupFactCode.SwornBond),
                    new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.ParentFirstCousin, FamilyEvidenceSource.CURATED_HISTORICAL, Lineage: LookupLineage.PATERNAL),
                    new LookupFact(LookupFactCategory.CLAN, LookupFactCode.Clanmate, FamilyEvidenceSource.LIVE, ClanId: "GI_CAO"),
                    new LookupFact(LookupFactCategory.HOSTILE, LookupFactCode.Hostile),
                }),
        };

        var counts = LookupDetailFormatter.CountConnections(rows);
        Assert.Equal(2, counts.Total);
        Assert.Equal(1, counts.Bonds);
        Assert.Equal(1, counts.Family);
        Assert.Equal(1, counts.Clan);
        Assert.Equal(1, counts.Household);
        Assert.Equal(1, counts.Hostile);

        Assert.Single(LookupDetailFormatter.FilterConnections(rows, LookupFilter.HOUSEHOLD));
        Assert.Single(LookupDetailFormatter.FilterConnections(rows, LookupFilter.CLAN));
        Assert.Single(LookupDetailFormatter.FilterConnections(rows, LookupFilter.FAMILY));
    }

    [Fact]
    public void FormatsGenderedAndNeutralKinshipHistoricalLastKnownAndDetailsOnlyFacts()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));

        // Unknown parental role stays neutral even when gender metadata is provided.
        var unknownParent = new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Parent, FamilyEvidenceSource.LIVE);
        Assert.Equal("Parent", LookupDetailFormatter.FormatFactLabel(unknownParent, HeroGender.MALE, text, true));

        // Child and Sibling use confirmed gender metadata and fall back to neutral when unknown.
        var child = new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Child, FamilyEvidenceSource.LIVE);
        Assert.Equal("Son", LookupDetailFormatter.FormatFactLabel(child, HeroGender.MALE, text, true));
        Assert.Equal("Daughter", LookupDetailFormatter.FormatFactLabel(child, HeroGender.FEMALE, text, true));
        Assert.Equal("Child", LookupDetailFormatter.FormatFactLabel(child, HeroGender.UNKNOWN, text, true));

        var fullSibling = new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling, FamilyEvidenceSource.SCENARIO, SiblingCertainty: LookupSiblingCertainty.FULL);
        Assert.Equal("Full Brother", LookupDetailFormatter.FormatFactLabel(fullSibling, HeroGender.MALE, text, true));
        Assert.Equal("Full Sibling", LookupDetailFormatter.FormatFactLabel(fullSibling, HeroGender.UNKNOWN, text, true));

        // Historical qualifier + lineage
        var historicalCousin = new LookupFact(
            LookupFactCategory.FAMILY,
            LookupFactCode.ParentFirstCousin,
            FamilyEvidenceSource.CURATED_HISTORICAL,
            Lineage: LookupLineage.PATERNAL);
        Assert.Equal("Historical · Paternal Parent's cousin", LookupDetailFormatter.FormatFactLabel(historicalCousin, HeroGender.MALE, text, true));

        // Last known qualifier
        var lastKnownRetainer = new LookupFact(
            LookupFactCategory.HOUSEHOLD,
            LookupFactCode.HouseholdRetainer,
            FamilyEvidenceSource.LIVE,
            LookupFactStatus.LAST_KNOWN);
        Assert.Equal("Last known · Retainer", LookupDetailFormatter.FormatFactLabel(lastKnownRetainer, HeroGender.UNKNOWN, text, true));

        // Details-only ClanAffiliation must NOT inflate +N role count on the compact row!
        var borrowedRow = new SocialLookupRow(
            new HeroRef("hero_xiahouyuan", "Xiahou Yuan"),
            LookupPartnerStatus.ACTIVE,
            Score: null,
            Filters: new[] { LookupFilter.HOUSEHOLD },
            Facts: new[]
            {
                new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.BorrowedRetainer, FamilyEvidenceSource.LIVE),
                new LookupFact(LookupFactCategory.CLAN, LookupFactCode.ClanAffiliation, FamilyEvidenceSource.LIVE, ClanId: "GI_XIAHOU"),
            });
        Assert.Equal("Borrowed retainer", LookupDetailFormatter.FormatRelationColumn(borrowedRow, LookupFilter.ALL, HeroGender.MALE, text));

        // Details view includes Relation & Score (no score), Your Household, Clan (separate affiliation), and Record Coverage.
        var sections = LookupDetailFormatter.BuildDetailsSections(
            borrowedRow,
            HeroGender.MALE,
            new[] { LookupCoverageNotice.HOUSEHOLD_INCOMPLETE },
            text);
        Assert.Equal(4, sections.Count);
        Assert.Contains(sections[0].Lines, l => l.Contains("—"));
        Assert.Contains(sections[1].Lines, l => l == "Borrowed retainer");
        Assert.Contains(sections[2].Lines, l => l == "Member of another clan");
        Assert.Contains(sections[3].Lines, l => l.Contains("incomplete"));
    }

    [Fact]
    public void FormatsVietnameseSemanticTermsAndEmptyStatesWithCoverageNotices()
    {
        var catalog = LoadLocale("vi");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("vi"));
        Assert.Equal("Huyết thống", catalog["filter.family"]);
        Assert.Equal("Gia tộc", catalog["filter.clan"]);
        Assert.Equal("Phủ đệ", catalog["filter.household"]);
        Assert.Equal("Phe & Thân quyến", catalog["circle"]);

        var fellowRow = new SocialLookupRow(
            new HeroRef("hero_xunyu", "Tuân Úc"),
            LookupPartnerStatus.ACTIVE,
            Score: null,
            Filters: new[] { LookupFilter.HOUSEHOLD },
            Facts: new[] { new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.FellowRetainer, FamilyEvidenceSource.LIVE) });
        var sections = LookupDetailFormatter.BuildDetailsSections(fellowRow, HeroGender.MALE, Array.Empty<LookupCoverageNotice>(), text);
        Assert.Contains(sections[1].Lines, l => l.Contains("Cùng phục vụ") && l.Contains("Cả hai cùng phục vụ trong phủ của bạn."));

        var emptyWithNotice = LookupDetailFormatter.FormatEmptyConnectionsMessage(
            hasAnyConnections: false,
            new[] { LookupCoverageNotice.CLAN_INCOMPLETE },
            text);
        Assert.Contains("Chưa có quan hệ nào được ghi nhận.", emptyWithNotice);
        Assert.Contains("Dữ liệu gia tộc trực tiếp hiện chưa đầy đủ.", emptyWithNotice);
    }

    [Fact]
    public void FellowRetainerDetailsNoteAppearsOnlyWhenActive()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));

        var activeRow = new SocialLookupRow(
            new HeroRef("hero_b", "Officer B"),
            LookupPartnerStatus.ACTIVE,
            Score: null,
            Filters: new[] { LookupFilter.HOUSEHOLD },
            Facts: new[] { new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.FellowRetainer, FamilyEvidenceSource.LIVE, LookupFactStatus.ACTIVE) });
        var staleRow = new SocialLookupRow(
            new HeroRef("hero_b", "Officer B"),
            LookupPartnerStatus.ACTIVE,
            Score: null,
            Filters: new[] { LookupFilter.HOUSEHOLD },
            Facts: new[] { new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.FellowRetainer, FamilyEvidenceSource.LIVE, LookupFactStatus.LAST_KNOWN) });

        var activeLines = LookupDetailFormatter.BuildDetailsSections(activeRow, HeroGender.MALE, Array.Empty<LookupCoverageNotice>(), text)
            .Single(s => s.Heading == catalog["lookup.details.section.household"]).Lines;
        Assert.Contains(activeLines, l => l.Contains("Both serve your household."));

        var staleLines = LookupDetailFormatter.BuildDetailsSections(staleRow, HeroGender.MALE, new[] { LookupCoverageNotice.HOUSEHOLD_INCOMPLETE }, text)
            .Single(s => s.Heading == catalog["lookup.details.section.household"]).Lines;
        Assert.Contains(staleLines, l => l.Contains("Last known") && !l.Contains("Both serve your household."));
    }

    [Fact]
    public void LastKnownAndHistoricalQualifiersBothAppearOnce()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));

        var fact = new LookupFact(
            LookupFactCategory.FAMILY,
            LookupFactCode.ParentFirstCousin,
            FamilyEvidenceSource.CURATED_HISTORICAL,
            LookupFactStatus.LAST_KNOWN,
            Lineage: LookupLineage.PATERNAL);
        var label = LookupDetailFormatter.FormatFactLabel(fact, HeroGender.MALE, text, includeQualifiers: true);

        Assert.Equal("Last known · Historical · Paternal Parent's cousin", label);
        Assert.Equal(1, label.Split("Last known").Length - 1);
        Assert.Equal(1, label.Split("Historical").Length - 1);
    }

    [Fact]
    public void SingleBrotherFactHasNoPlusOneUntilDistinctClanRoleAdded()
    {
        var catalog = LoadLocale("en");
        var text = TextFrom(catalog, CultureInfo.GetCultureInfo("en"));

        var brotherOnly = new SocialLookupRow(
            new HeroRef("hero_b", "Officer B"),
            LookupPartnerStatus.ACTIVE,
            Score: null,
            Filters: new[] { LookupFilter.FAMILY },
            Facts: new[] { new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Brother, FamilyEvidenceSource.LIVE, LookupFactStatus.ACTIVE) });

        Assert.Equal("Brother", LookupDetailFormatter.FormatRelationColumn(brotherOnly, LookupFilter.ALL, HeroGender.MALE, text));
        var familyLines = LookupDetailFormatter.BuildDetailsSections(brotherOnly, HeroGender.MALE, Array.Empty<LookupCoverageNotice>(), text)
            .Single(s => s.Heading == catalog["lookup.details.section.family"]).Lines;
        Assert.Single(familyLines);

        var brotherAndClan = brotherOnly with
        {
            Filters = new[] { LookupFilter.FAMILY, LookupFilter.CLAN },
            Facts = new[]
            {
                new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Brother, FamilyEvidenceSource.LIVE, LookupFactStatus.ACTIVE),
                new LookupFact(LookupFactCategory.CLAN, LookupFactCode.Clanmate, FamilyEvidenceSource.LIVE, LookupFactStatus.ACTIVE, ClanId: "GI_1"),
            },
        };
        Assert.Equal("Brother", LookupDetailFormatter.FormatRelationColumn(brotherAndClan, LookupFilter.ALL, HeroGender.MALE, text));
    }

    [Fact]
    public void LookupLocalesPreserveMeaningAndArguments()
    {
        var localesDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Hvtk.Social.UI/Locales"));
        var en = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(localesDir, "en.json")))!;
        var placeholderRegex = new System.Text.RegularExpressions.Regex(@"\{(\d+)\}");

        foreach (var locale in new[] { "en", "vi", "ja", "ko", "zh-Hans", "zh-Hant" })
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(localesDir, $"{locale}.json")))!;
            foreach (var (key, enValue) in en)
            {
                if (!key.StartsWith("lookup.", StringComparison.Ordinal))
                    continue;
                Assert.True(dict.TryGetValue(key, out var val), $"Missing key '{key}' in {locale}.json");
                Assert.False(string.IsNullOrWhiteSpace(val), $"Blank key '{key}' in {locale}.json");
                Assert.NotEqual(key, val);

                var enArgs = placeholderRegex.Matches(enValue).Select(m => m.Value).OrderBy(x => x).ToArray();
                var locArgs = placeholderRegex.Matches(val!).Select(m => m.Value).OrderBy(x => x).ToArray();
                Assert.Equal(enArgs, locArgs);
            }

            Assert.NotEqual(dict["filter.household"], dict["filter.clan"]);
            Assert.NotEqual(dict["lookup.sibling.full"], dict["lookup.sibling.half"]);
            Assert.NotEqual(dict["lookup.qualifier.lastKnown"], dict["lookup.qualifier.historical"]);
            Assert.NotEqual("Đồng môn", dict["lookup.role.fellowRetainer"]);
            Assert.NotEqual("同門", dict["lookup.role.fellowRetainer"]);
            // M2 Hero Lifecycle D9: lookup.status.inactive removed; You & Deceased retained.
            Assert.False(dict.ContainsKey("lookup.status.inactive"), $"{locale}: lookup.status.inactive must be removed");
            Assert.True(dict.ContainsKey("lookup.status.player"), $"{locale}: lookup.status.player missing");
            Assert.True(dict.ContainsKey("lookup.status.deceased"), $"{locale}: lookup.status.deceased missing");
        }
    }

    [Fact]
    public void L11_VisibleConnectionsFiltersLegacyNotInPlayRowsWhileKeepingActiveAndDeceased()
    {
        var active = new SocialLookupRow(
            new HeroRef("WJ7", "Cao Chong"),
            LookupPartnerStatus.ACTIVE,
            null,
            new[] { LookupFilter.FAMILY },
            new[] { new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Child) });
        var deceased = new SocialLookupRow(
            new HeroRef("WJ10105", "Cao Ang"),
            LookupPartnerStatus.DECEASED,
            null,
            new[] { LookupFilter.FAMILY },
            new[] { new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Child) });
        var legacyNotInPlay = new SocialLookupRow(
            new HeroRef("WJ10250", "Sun Hao"),
            LookupPartnerStatus.NOT_IN_PLAY,
            null,
            new[] { LookupFilter.FAMILY },
            new[] { new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Grandchild) });

        var visible = LookupDetailFormatter.VisibleConnections(new[] { active, legacyNotInPlay, deceased });
        Assert.Equal(2, visible.Count);
        Assert.Equal(new[] { "WJ7", "WJ10105" }, visible.Select(r => r.Partner.HeroId).ToArray());

        var counts = LookupDetailFormatter.CountConnections(visible);
        Assert.Equal(2, counts.Total);
        Assert.Equal(2, counts.Family);
    }

    [Fact]
    public void U01_U02_U03_U04_CompactRelationLabelsDropSuffixAndLineageWhileDetailsKeepFullFactsAndPositiveScores()
    {
        var en = LoadLocale("en");
        var text = TextFrom(en, CultureInfo.GetCultureInfo("en"));

        // U01: Cao Hong -> Cao Ren (FIRST_COUSIN paternal curated, FELLOW_RETAINER live, CLANMATE scenario-start).
        var caoRenRow = new SocialLookupRow(
            new HeroRef("WJ10036", "Cao Ren"),
            LookupPartnerStatus.ACTIVE,
            Score: new SocialLookupScore(new RelationMetrics(Favor: 1100), RelationLevel: RelationLevel.BEST_FRIEND),
            Filters: new[] { LookupFilter.FAMILY, LookupFilter.HOUSEHOLD },
            Facts: new[]
            {
                new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.FirstCousin, FamilyEvidenceSource.CURATED_HISTORICAL, Lineage: LookupLineage.PATERNAL),
                new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.FellowRetainer, FamilyEvidenceSource.LIVE),
                new LookupFact(LookupFactCategory.CLAN, LookupFactCode.Clanmate, FamilyEvidenceSource.SCENARIO, LookupFactStatus.AT_SCENARIO_START, ClanId: "GI_CAO"),
            });
        Assert.Equal("Cousin", LookupDetailFormatter.FormatRelationColumn(caoRenRow, LookupFilter.ALL, HeroGender.MALE, text));
        Assert.Equal("Cousin", LookupDetailFormatter.FormatRelationColumn(caoRenRow, LookupFilter.FAMILY, HeroGender.MALE, text));
        Assert.Equal("Fellow retainer", LookupDetailFormatter.FormatRelationColumn(caoRenRow, LookupFilter.HOUSEHOLD, HeroGender.MALE, text));
        Assert.Equal("+1100", LookupDetailFormatter.FormatScoreColumn(caoRenRow.Score));

        var details = LookupDetailFormatter.BuildDetailsSections(caoRenRow, HeroGender.MALE, Array.Empty<LookupCoverageNotice>(), text);
        Assert.Contains(details.Single(s => s.Heading == en["lookup.details.section.family"]).Lines,
            l => l == "Historical · Paternal First cousin");
        Assert.Contains(details.Single(s => s.Heading == en["lookup.details.section.household"]).Lines,
            l => l.Contains("Fellow retainer") && l.Contains("Both serve your household."));
        Assert.Contains(details.Single(s => s.Heading == en["lookup.details.section.clan"]).Lines,
            l => l == "At scenario start · Clanmate");

        // Parent's cousin and Cousin's child must NOT collapse into Cousin.
        Assert.Equal("Parent's cousin", LookupDetailFormatter.FormatCompactFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.ParentFirstCousin, Lineage: LookupLineage.PATERNAL), HeroGender.MALE, text));
        Assert.Equal("Cousin's child", LookupDetailFormatter.FormatCompactFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.FirstCousinChild, Lineage: LookupLineage.MATERNAL), HeroGender.MALE, text));

        // U02: Cao Pi -> Cao Zhi (Full Brother + scenario-only Clanmate, and with live Household).
        var caoZhiRow = new SocialLookupRow(
            new HeroRef("WJ9", "Cao Zhi"),
            LookupPartnerStatus.ACTIVE,
            Score: new SocialLookupScore(new RelationMetrics(Favor: 1), RelationLevel: RelationLevel.ACQUAINTED),
            Filters: new[] { LookupFilter.FAMILY },
            Facts: new[]
            {
                new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Brother, FamilyEvidenceSource.LIVE, SiblingCertainty: LookupSiblingCertainty.FULL),
                new LookupFact(LookupFactCategory.CLAN, LookupFactCode.Clanmate, FamilyEvidenceSource.SCENARIO, LookupFactStatus.AT_SCENARIO_START),
            });
        Assert.Equal("Full Brother", LookupDetailFormatter.FormatRelationColumn(caoZhiRow, LookupFilter.ALL, HeroGender.MALE, text));
        Assert.Equal("+1", LookupDetailFormatter.FormatScoreColumn(caoZhiRow.Score));

        var caoZhiWithHousehold = caoZhiRow with
        {
            Filters = new[] { LookupFilter.FAMILY, LookupFilter.HOUSEHOLD },
            Facts = caoZhiRow.Facts.Append(new LookupFact(LookupFactCategory.HOUSEHOLD, LookupFactCode.FellowRetainer, FamilyEvidenceSource.LIVE)).ToArray(),
        };
        Assert.Equal("Full Brother", LookupDetailFormatter.FormatRelationColumn(caoZhiWithHousehold, LookupFilter.ALL, HeroGender.MALE, text));

        // U03: Grandfather with lineage, Last known, hostile + family, score-only, neutral.
        var grandfatherRow = new SocialLookupRow(
            new HeroRef("WJ10819", "Cao Song"),
            LookupPartnerStatus.DECEASED,
            Score: null,
            Filters: new[] { LookupFilter.FAMILY },
            Facts: new[]
            {
                new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Grandparent, FamilyEvidenceSource.CURATED_HISTORICAL, LookupFactStatus.LAST_KNOWN, Lineage: LookupLineage.PATERNAL),
            });
        Assert.Equal("Grandfather", LookupDetailFormatter.FormatRelationColumn(grandfatherRow, LookupFilter.ALL, HeroGender.MALE, text));
        Assert.Contains(
            LookupDetailFormatter.BuildDetailsSections(grandfatherRow, HeroGender.MALE, Array.Empty<LookupCoverageNotice>(), text)
                .Single(s => s.Heading == en["lookup.details.section.family"]).Lines,
            l => l == "Last known · Historical · Paternal Grandfather");

        var hostileKin = new SocialLookupRow(
            new HeroRef("WJ20001", "Rival Kin"),
            LookupPartnerStatus.ACTIVE,
            Score: new SocialLookupScore(new RelationMetrics(Favor: -200), RelationLevel: RelationLevel.GRUDGE),
            Filters: new[] { LookupFilter.FAMILY, LookupFilter.HOSTILE },
            Facts: new[]
            {
                new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.FirstCousin, Lineage: LookupLineage.PATERNAL),
                new LookupFact(LookupFactCategory.HOSTILE, LookupFactCode.Hostile),
            });
        Assert.Equal("Cousin · Grudge (-2)", LookupDetailFormatter.FormatRelationColumn(hostileKin, LookupFilter.ALL, HeroGender.MALE, text));

        // U04: Multi-locale check for compact Cousin across all 6 locales.
        foreach (var code in AllLocales)
        {
            var loc = LoadLocale(code);
            var locText = TextFrom(loc, CultureInfo.InvariantCulture);
            var compact = LookupDetailFormatter.FormatRelationColumn(caoRenRow, LookupFilter.ALL, HeroGender.MALE, locText);
            Assert.Equal(loc["lookup.role.cousin"], compact);
            Assert.DoesNotContain("+1", compact);
            Assert.DoesNotContain("+2", compact);
        }
    }
}
