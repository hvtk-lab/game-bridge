using Hvtk.Bridge.Wire;
using System.Text;

namespace Hvtk.Social.UI.Formatting;

internal enum ConnectionTone
{
    Bond,
    Romance,
    Family,
    Household,
    Clan,
    Hostile,
    Friendly,
}

internal readonly record struct ConnectionCounts(
    int Total,
    int Bonds,
    int Family,
    int Clan,
    int Household,
    int Hostile);

internal readonly record struct LookupDetailsSection(string Heading, IReadOnlyList<string> Lines);

internal static class LookupDetailFormatter
{
    public static bool IsDetailsOnlyFact(LookupFact fact) =>
        fact.Status == LookupFactStatus.AT_SCENARIO_START || fact.Code == LookupFactCode.ClanAffiliation;

    /// <summary>
    /// Defensive client-side visibility filter (M2 Hero Lifecycle D9/D15, L11): hides legacy
    /// <see cref="LookupPartnerStatus.NOT_IN_PLAY"/> rows from older servers before counts, filters,
    /// pagination, and Details rendering.
    /// </summary>
    public static IReadOnlyList<SocialLookupRow> VisibleConnections(IReadOnlyList<SocialLookupRow>? rows)
    {
        if (rows == null || rows.Count == 0)
            return Array.Empty<SocialLookupRow>();
        List<SocialLookupRow>? filtered = null;
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].PartnerStatus == LookupPartnerStatus.NOT_IN_PLAY)
            {
                if (filtered == null)
                {
                    filtered = new List<SocialLookupRow>(rows.Count - 1);
                    for (var j = 0; j < i; j++)
                        filtered.Add(rows[j]);
                }
            }
            else
            {
                filtered?.Add(rows[i]);
            }
        }
        return filtered ?? rows;
    }

    public static IReadOnlyList<SocialLookupRow> FilterConnections(
        IReadOnlyList<SocialLookupRow> rows,
        LookupFilter filter)
    {
        if (filter == LookupFilter.ALL)
            return rows;
        var filtered = new List<SocialLookupRow>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
            if (MatchesFilter(rows[i], filter))
                filtered.Add(rows[i]);
        return filtered;
    }

    public static bool MatchesFilter(SocialLookupRow row, LookupFilter filter)
    {
        if (filter == LookupFilter.ALL)
            return true;
        for (var i = 0; i < row.Filters.Count; i++)
            if (row.Filters[i] == filter)
                return true;
        return false;
    }

    public static ConnectionCounts CountConnections(IReadOnlyList<SocialLookupRow> rows)
    {
        var bonds = 0;
        var family = 0;
        var clan = 0;
        var household = 0;
        var hostile = 0;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (MatchesFilter(row, LookupFilter.BONDS)) bonds++;
            if (MatchesFilter(row, LookupFilter.FAMILY)) family++;
            if (MatchesFilter(row, LookupFilter.CLAN)) clan++;
            if (MatchesFilter(row, LookupFilter.HOUSEHOLD)) household++;
            if (MatchesFilter(row, LookupFilter.HOSTILE)) hostile++;
        }
        return new ConnectionCounts(rows.Count, bonds, family, clan, household, hostile);
    }

    public static ConnectionTone ClassifyRow(SocialLookupRow row, LookupFilter activeFilter = LookupFilter.ALL)
    {
        if (activeFilter == LookupFilter.HOSTILE || (row.Score != null && LevelOf(row.Score) < 0))
            return ConnectionTone.Hostile;
        var primary = SelectPrimaryRowFact(row, activeFilter);
        if (primary == null)
            return ConnectionTone.Friendly;
        return primary.Category switch
        {
            LookupFactCategory.BOND => primary.Code is LookupFactCode.Spouse or LookupFactCode.Lover or LookupFactCode.Beloved
                ? ConnectionTone.Romance
                : ConnectionTone.Bond,
            LookupFactCategory.FAMILY => ConnectionTone.Family,
            LookupFactCategory.HOUSEHOLD => ConnectionTone.Household,
            LookupFactCategory.CLAN => ConnectionTone.Clan,
            LookupFactCategory.HOSTILE => ConnectionTone.Hostile,
            _ => ConnectionTone.Friendly,
        };
    }

    public static string ResolvePartnerName(
        SocialLookupRow row,
        Func<string, string?> findName)
    {
        var rosterName = findName(row.Partner.HeroId);
        if (!string.IsNullOrWhiteSpace(rosterName))
            return rosterName;
        if (!string.IsNullOrWhiteSpace(row.Partner.Name))
            return row.Partner.Name;
        return row.Partner.HeroId;
    }

    public static string FormatScoreColumn(SocialLookupScore? score)
    {
        if (score == null)
            return "—";
        var total = TotalScore(score.Metrics);
        return total > 0 ? $"+{total}" : total.ToString();
    }

    public static int TotalScore(RelationMetrics metrics) =>
        metrics.Favor + metrics.Respect + metrics.Gratitude + metrics.Approval;

    public static int PointsToLevel(int points) => points switch
    {
        >= 1300 => 5,
        >= 1000 => 4,
        >= 600 => 3,
        >= 300 => 2,
        >= 100 => 1,
        >= 0 => 0,
        >= -149 => -1,
        >= -299 => -2,
        _ => -3,
    };

    public static int LevelOf(SocialLookupScore score) => score.RelationLevel switch
    {
        RelationLevel.BLOOD_FEUD => -6,
        RelationLevel.MORTAL_ENEMIES => -5,
        RelationLevel.BITTER_ENEMIES => -4,
        RelationLevel.ANTAGONISTIC => -3,
        RelationLevel.GRUDGE => -2,
        RelationLevel.AT_ODDS => -1,
        RelationLevel.UNACQUAINTED => 0,
        RelationLevel.ACQUAINTED => 1,
        RelationLevel.FRIEND => 2,
        RelationLevel.GOOD_FRIEND => 3,
        RelationLevel.BEST_FRIEND => 4,
        RelationLevel.BONDED => 5,
        RelationLevel.KINDRED => 6,
        RelationLevel.LIFEBOUND => 7,
        _ => PointsToLevel(TotalScore(score.Metrics)),
    };

    public static LookupFact? SelectPrimaryRowFact(SocialLookupRow row, LookupFilter activeFilter)
    {
        var rowFacts = GetDistinctRowFacts(row);
        if (rowFacts.Count == 0)
            return null;

        if (activeFilter != LookupFilter.ALL)
        {
            for (var i = 0; i < rowFacts.Count; i++)
                if (FactMatchesFilter(rowFacts[i], activeFilter))
                    return rowFacts[i];
        }

        // In All: prefer active bond, then family, household/service, clan, hostile.
        LookupFactCategory[] order =
        {
            LookupFactCategory.BOND,
            LookupFactCategory.FAMILY,
            LookupFactCategory.HOUSEHOLD,
            LookupFactCategory.CLAN,
            LookupFactCategory.HOSTILE,
        };
        for (var c = 0; c < order.Length; c++)
        {
            for (var i = 0; i < rowFacts.Count; i++)
                if (rowFacts[i].Category == order[c])
                    return rowFacts[i];
        }
        return rowFacts[0];
    }

    public static string FormatRelationColumn(
        SocialLookupRow row,
        LookupFilter activeFilter,
        HeroGender partnerGender,
        Func<string, object[], string> text)
    {
        var rowFacts = GetDistinctRowFacts(row);
        var primary = SelectPrimaryRowFact(row, activeFilter);
        var hasScore = row.Score != null;
        var level = hasScore ? LevelOf(row.Score!) : 0;
        var isHostile = hasScore && level < 0;
        var tierName = hasScore ? text($"level.{Math.Clamp(level, -6, 7)}", Array.Empty<object>()) : "";

        if (primary == null)
        {
            if (!hasScore)
                return text("noRelation", Array.Empty<object>());
            return isHostile
                ? $"{text("HOSTILE", Array.Empty<object>())} · {tierName} ({level})"
                : tierName;
        }

        string headline;
        if (primary.Category == LookupFactCategory.HOSTILE)
        {
            headline = hasScore
                ? $"{text("HOSTILE", Array.Empty<object>())} · {tierName} ({level})"
                : text("HOSTILE", Array.Empty<object>());
        }
        else
        {
            headline = FormatFactLabel(primary, partnerGender, text, includeQualifiers: true);
            if (isHostile && activeFilter == LookupFilter.ALL)
                headline = $"{headline} · {tierName} ({level})";
        }

        // Count additional distinct non-hostile row roles (avoid double-counting hostility already shown).
        var extraCount = 0;
        for (var i = 0; i < rowFacts.Count; i++)
        {
            var fact = rowFacts[i];
            if (ReferenceEquals(fact, primary))
                continue;
            if (fact.Category == LookupFactCategory.HOSTILE && isHostile && activeFilter == LookupFilter.ALL)
                continue;
            extraCount++;
        }

        return extraCount > 0 ? $"{headline} · +{extraCount}" : headline;
    }

    public static string FormatFactLabel(
        LookupFact fact,
        HeroGender partnerGender,
        Func<string, object[], string> text,
        bool includeQualifiers)
    {
        var core = FormatCoreRole(fact, partnerGender, text);

        // Apply lineage prefix for extended kinship when confirmed.
        if (fact.Lineage is { } lineage &&
            fact.Code is LookupFactCode.Grandparent or LookupFactCode.Grandchild
                or LookupFactCode.ParentSibling or LookupFactCode.SiblingChild
                or LookupFactCode.FirstCousin or LookupFactCode.ParentFirstCousin
                or LookupFactCode.FirstCousinChild)
        {
            var lineageKey = lineage == LookupLineage.PATERNAL ? "lookup.lineage.paternal" : "lookup.lineage.maternal";
            core = text(lineageKey, new object[] { core });
        }

        if (!includeQualifiers)
            return core;

        // F2: Preserve Historical attribution alongside Last known or At scenario start when both apply.
        if (fact.Source == FamilyEvidenceSource.CURATED_HISTORICAL)
            core = text("lookup.qualifier.historical", new object[] { core });

        if (fact.Status == LookupFactStatus.LAST_KNOWN)
            return text("lookup.qualifier.lastKnown", new object[] { core });
        if (fact.Status == LookupFactStatus.AT_SCENARIO_START)
            return text("lookup.qualifier.scenarioStart", new object[] { core });
        return core;
    }

    public static IReadOnlyList<LookupDetailsSection> BuildDetailsSections(
        SocialLookupRow row,
        HeroGender partnerGender,
        IReadOnlyList<LookupCoverageNotice> coverageNotices,
        Func<string, object[], string> text)
    {
        var sections = new List<LookupDetailsSection>();

        // 1. Bonds & Score / Hostility
        var bondAndScoreLines = new List<string>();
        for (var i = 0; i < row.Facts.Count; i++)
        {
            var f = row.Facts[i];
            if (f.Category == LookupFactCategory.BOND)
                bondAndScoreLines.Add(FormatFactLabel(f, partnerGender, text, includeQualifiers: true));
        }
        if (row.Score is { } score)
        {
            var level = LevelOf(score);
            var tierName = text($"level.{Math.Clamp(level, -6, 7)}", Array.Empty<object>());
            var total = TotalScore(score.Metrics);
            var scoreText = total > 0 ? $"+{total}" : total.ToString();
            bondAndScoreLines.Add(text("lookup.details.scoreLine", new object[] { tierName, scoreText }));
            bondAndScoreLines.Add(text(
                "lookup.details.metricsBreakdown",
                new object[] { score.Metrics.Favor, score.Metrics.Respect, score.Metrics.Gratitude, score.Metrics.Approval }));
        }
        else
        {
            bondAndScoreLines.Add(text("lookup.details.noScore", Array.Empty<object>()));
        }
        if (bondAndScoreLines.Count > 0)
            sections.Add(new LookupDetailsSection(text("lookup.details.section.relation", Array.Empty<object>()), bondAndScoreLines));

        // 2. Family
        var familyLines = new List<string>();
        for (var i = 0; i < row.Facts.Count; i++)
        {
            var f = row.Facts[i];
            if (f.Category == LookupFactCategory.FAMILY)
                familyLines.Add(FormatFactLabel(f, partnerGender, text, includeQualifiers: true));
        }
        if (familyLines.Count > 0)
            sections.Add(new LookupDetailsSection(text("lookup.details.section.family", Array.Empty<object>()), familyLines));

        // 3. Household service
        var householdLines = new List<string>();
        for (var i = 0; i < row.Facts.Count; i++)
        {
            var f = row.Facts[i];
            if (f.Category != LookupFactCategory.HOUSEHOLD)
                continue;
            var label = FormatFactLabel(f, partnerGender, text, includeQualifiers: true);
            // F1: Only state present-tense co-service when FELLOW_RETAINER is ACTIVE.
            if (f.Code == LookupFactCode.FellowRetainer && f.Status == LookupFactStatus.ACTIVE)
                label = $"{label} — {text("lookup.details.fellowRetainerNote", Array.Empty<object>())}";
            householdLines.Add(label);
        }
        if (householdLines.Count > 0)
            sections.Add(new LookupDetailsSection(text("lookup.details.section.household", Array.Empty<object>()), householdLines));

        // 4. Clan
        var clanLines = new List<string>();
        for (var i = 0; i < row.Facts.Count; i++)
        {
            var f = row.Facts[i];
            if (f.Category == LookupFactCategory.CLAN)
                clanLines.Add(FormatFactLabel(f, partnerGender, text, includeQualifiers: true));
        }
        if (clanLines.Count > 0)
            sections.Add(new LookupDetailsSection(text("lookup.details.section.clan", Array.Empty<object>()), clanLines));

        // 5. Coverage notices if relevant
        if (coverageNotices.Count > 0)
        {
            var noticeLines = new List<string>(coverageNotices.Count);
            for (var i = 0; i < coverageNotices.Count; i++)
                noticeLines.Add(FormatCoverageNotice(coverageNotices[i], text));
            sections.Add(new LookupDetailsSection(text("lookup.details.section.records", Array.Empty<object>()), noticeLines));
        }

        return sections;
    }

    public static string FormatCoverageNotice(LookupCoverageNotice notice, Func<string, object[], string> text) => notice switch
    {
        LookupCoverageNotice.FAMILY_INCOMPLETE => text("lookup.notice.familyIncomplete", Array.Empty<object>()),
        LookupCoverageNotice.CLAN_INCOMPLETE => text("lookup.notice.clanIncomplete", Array.Empty<object>()),
        LookupCoverageNotice.HOUSEHOLD_INCOMPLETE => text("lookup.notice.householdIncomplete", Array.Empty<object>()),
        _ => notice.ToString(),
    };

    public static string FormatEmptyConnectionsMessage(
        bool hasAnyConnections,
        IReadOnlyList<LookupCoverageNotice> coverageNotices,
        Func<string, object[], string> text)
    {
        var baseMsg = text(hasAnyConnections ? "lookup.noFilterMatches" : "lookup.noConnectionsYet", Array.Empty<object>());
        if (coverageNotices.Count == 0)
            return baseMsg;
        var sb = new StringBuilder(baseMsg);
        for (var i = 0; i < coverageNotices.Count; i++)
            sb.Append('\n').Append(FormatCoverageNotice(coverageNotices[i], text));
        return sb.ToString();
    }

    private static List<LookupFact> GetDistinctRowFacts(SocialLookupRow row)
    {
        var list = new List<LookupFact>(row.Facts.Count);
        for (var i = 0; i < row.Facts.Count; i++)
        {
            var f = row.Facts[i];
            if (!IsDetailsOnlyFact(f))
                list.Add(f);
        }
        return list;
    }

    private static bool FactMatchesFilter(LookupFact fact, LookupFilter filter) => filter switch
    {
        LookupFilter.BONDS => fact.Category == LookupFactCategory.BOND,
        LookupFilter.FAMILY => fact.Category == LookupFactCategory.FAMILY,
        LookupFilter.CLAN => fact.Category == LookupFactCategory.CLAN,
        LookupFilter.HOUSEHOLD => fact.Category == LookupFactCategory.HOUSEHOLD,
        LookupFilter.HOSTILE => fact.Category == LookupFactCategory.HOSTILE,
        _ => true,
    };

    private static string FormatCoreRole(
        LookupFact fact,
        HeroGender partnerGender,
        Func<string, object[], string> text)
    {
        string roleText = fact.Code switch
        {
            LookupFactCode.Spouse => text("SPOUSE", Array.Empty<object>()),
            LookupFactCode.Lover => text("LOVER", Array.Empty<object>()),
            LookupFactCode.Beloved => text("BELOVED", Array.Empty<object>()),
            LookupFactCode.SwornBond => text("SWORN_SIBLING", Array.Empty<object>()),
            LookupFactCode.Hostile => text("HOSTILE", Array.Empty<object>()),
            LookupFactCode.Father => text("FATHER", Array.Empty<object>()),
            LookupFactCode.Mother => text("MOTHER", Array.Empty<object>()),
            // D7: Reverse child-only record has unknown parental role and stays neutral.
            LookupFactCode.Parent => text("lookup.role.parent", Array.Empty<object>()),
            LookupFactCode.Child => partnerGender switch
            {
                HeroGender.MALE => text("lookup.role.son", Array.Empty<object>()),
                HeroGender.FEMALE => text("lookup.role.daughter", Array.Empty<object>()),
                _ => text("CHILD", Array.Empty<object>()),
            },
            LookupFactCode.Brother => FormatSiblingWithCertainty(
                text("BROTHER", Array.Empty<object>()), fact.SiblingCertainty, text),
            LookupFactCode.Sister => FormatSiblingWithCertainty(
                text("SISTER", Array.Empty<object>()), fact.SiblingCertainty, text),
            LookupFactCode.Sibling => FormatSiblingWithCertainty(
                partnerGender switch
                {
                    HeroGender.MALE => text("BROTHER", Array.Empty<object>()),
                    HeroGender.FEMALE => text("SISTER", Array.Empty<object>()),
                    _ => text("SIBLING", Array.Empty<object>()),
                },
                fact.SiblingCertainty,
                text),
            LookupFactCode.Grandparent => partnerGender switch
            {
                HeroGender.MALE => text("lookup.role.grandfather", Array.Empty<object>()),
                HeroGender.FEMALE => text("lookup.role.grandmother", Array.Empty<object>()),
                _ => text("lookup.role.grandparent", Array.Empty<object>()),
            },
            LookupFactCode.Grandchild => partnerGender switch
            {
                HeroGender.MALE => text("lookup.role.grandson", Array.Empty<object>()),
                HeroGender.FEMALE => text("lookup.role.granddaughter", Array.Empty<object>()),
                _ => text("lookup.role.grandchild", Array.Empty<object>()),
            },
            LookupFactCode.ParentSibling => partnerGender switch
            {
                HeroGender.MALE => text("lookup.role.uncle", Array.Empty<object>()),
                HeroGender.FEMALE => text("lookup.role.aunt", Array.Empty<object>()),
                _ => text("lookup.role.parentSibling", Array.Empty<object>()),
            },
            LookupFactCode.SiblingChild => partnerGender switch
            {
                HeroGender.MALE => text("lookup.role.nephew", Array.Empty<object>()),
                HeroGender.FEMALE => text("lookup.role.niece", Array.Empty<object>()),
                _ => text("lookup.role.siblingChild", Array.Empty<object>()),
            },
            LookupFactCode.FirstCousin => text("lookup.role.firstCousin", Array.Empty<object>()),
            LookupFactCode.ParentFirstCousin => text("lookup.role.parentFirstCousin", Array.Empty<object>()),
            LookupFactCode.FirstCousinChild => text("lookup.role.firstCousinChild", Array.Empty<object>()),
            LookupFactCode.HouseholdPrincipal => text("lookup.role.householdPrincipal", Array.Empty<object>()),
            LookupFactCode.HouseholdRetainer => text("lookup.role.householdRetainer", Array.Empty<object>()),
            LookupFactCode.BorrowedRetainer => text("lookup.role.borrowedRetainer", Array.Empty<object>()),
            LookupFactCode.FellowRetainer => text("lookup.role.fellowRetainer", Array.Empty<object>()),
            LookupFactCode.ClanHead => text("lookup.role.clanHead", Array.Empty<object>()),
            LookupFactCode.ClanMember => text("lookup.role.clanMember", Array.Empty<object>()),
            LookupFactCode.Clanmate => text("lookup.role.clanmate", Array.Empty<object>()),
            LookupFactCode.ClanAffiliation => text("lookup.role.clanAffiliation", Array.Empty<object>()),
            _ => fact.Code.ToString(),
        };
        return roleText;
    }

    private static string FormatSiblingWithCertainty(
        string baseRole,
        LookupSiblingCertainty? certainty,
        Func<string, object[], string> text) => certainty switch
    {
        LookupSiblingCertainty.FULL => text("lookup.sibling.full", new object[] { baseRole }),
        LookupSiblingCertainty.HALF => text("lookup.sibling.half", new object[] { baseRole }),
        _ => baseRole,
    };
}
