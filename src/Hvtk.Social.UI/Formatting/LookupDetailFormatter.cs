using Hvtk.Bridge.Wire;
using System.Text;

namespace Hvtk.Social.UI.Formatting;

internal enum ConnectionFilter
{
    All,
    Bonds,
    Family,
    Hostile,
}

internal enum ConnectionTone
{
    Bond,
    Romance,
    Family,
    Hostile,
    Friendly,
}

internal readonly record struct ConnectionCounts(int Total, int Bonds, int Family, int Hostile);

internal static class LookupDetailFormatter
{
    internal const int MaxNpcConnections = 6;
    internal const int MaxRecentEvents = 2;

    public static ConnectionTone ClassifyConnection(SocialRelationship relationship)
    {
        if (LevelOf(relationship) < 0)
            return ConnectionTone.Hostile;
        if (relationship.SpecialRole is { } role)
            return role switch
            {
                SpecialRelationType.SPOUSE or SpecialRelationType.LOVER or SpecialRelationType.BELOVED => ConnectionTone.Romance,
                SpecialRelationType.SWORN_BOND => ConnectionTone.Bond,
                SpecialRelationType.FATHER or SpecialRelationType.MOTHER or SpecialRelationType.CHILD
                    or SpecialRelationType.BROTHER or SpecialRelationType.SISTER => ConnectionTone.Family,
                _ => ConnectionTone.Friendly,
            };
        return relationship.KinshipKind != null ? ConnectionTone.Family : ConnectionTone.Friendly;
    }

    public static bool MatchesFilter(SocialRelationship relationship, ConnectionFilter filter) => filter switch
    {
        ConnectionFilter.All => true,
        ConnectionFilter.Hostile => LevelOf(relationship) < 0,
        ConnectionFilter.Family => relationship.SpecialRole is SpecialRelationType.FATHER or SpecialRelationType.MOTHER
            or SpecialRelationType.CHILD or SpecialRelationType.BROTHER or SpecialRelationType.SISTER
            || (relationship.SpecialRole == null && relationship.KinshipKind != null),
        ConnectionFilter.Bonds => relationship.SpecialRole is SpecialRelationType.SWORN_BOND
            or SpecialRelationType.SPOUSE or SpecialRelationType.LOVER or SpecialRelationType.BELOVED,
        _ => true,
    };

    public static IReadOnlyList<SocialRelationship> FilterConnections(
        IReadOnlyList<SocialRelationship> npcConnections,
        ConnectionFilter filter)
    {
        if (filter == ConnectionFilter.All)
            return npcConnections;
        var filtered = new List<SocialRelationship>(npcConnections.Count);
        for (var i = 0; i < npcConnections.Count; i++)
            if (MatchesFilter(npcConnections[i], filter))
                filtered.Add(npcConnections[i]);
        return filtered;
    }

    public static ConnectionCounts CountConnections(IReadOnlyList<SocialRelationship> npcConnections)
    {
        var bonds = 0;
        var family = 0;
        var hostile = 0;
        for (var i = 0; i < npcConnections.Count; i++)
        {
            var rel = npcConnections[i];
            if (MatchesFilter(rel, ConnectionFilter.Bonds)) bonds++;
            if (MatchesFilter(rel, ConnectionFilter.Family)) family++;
            if (MatchesFilter(rel, ConnectionFilter.Hostile)) hostile++;
        }
        return new ConnectionCounts(npcConnections.Count, bonds, family, hostile);
    }

    public static string PartnerIdOf(SocialRelationship relationship, string selectedHeroId) =>
        PartnerRef(relationship, selectedHeroId).HeroId;

    public static string FormatRelationColumn(
        SocialRelationship relationship,
        Func<SpecialRelationType, string> roleLabel,
        Func<string, object[], string> text)
    {
        var level = LevelOf(relationship);
        var tierName = text($"level.{Math.Clamp(level, -6, 7)}", Array.Empty<object>());
        if (relationship.SpecialRole is { } role)
        {
            var roleName = roleLabel(role);
            return level < 0 ? $"{roleName} · {tierName} ({level})" : roleName;
        }
        if (relationship.KinshipKind is { } kinship)
        {
            var kinshipName = text($"kinship.{kinship}", Array.Empty<object>());
            return level < 0 ? $"{kinshipName} · {tierName} ({level})" : kinshipName;
        }
        return level < 0
            ? $"{text("HOSTILE", Array.Empty<object>())} · {tierName} ({level})"
            : tierName;
    }

    public static string FormatScoreColumn(RelationMetrics metrics)
    {
        var total = TotalScore(metrics);
        return total > 0 ? $"+{total}" : total.ToString();
    }

    public static IReadOnlyList<SocialRelationship> FilterVisibleConnections(
        IReadOnlyList<SocialRelationship> relationships,
        string selectedHeroId)
    {
        var result = new List<SocialRelationship>();
        for (var i = 0; i < relationships.Count; i++)
        {
            var rel = relationships[i];
            if (rel.SpecialRole == null && rel.KinshipKind == null && LevelOf(rel) == 0)
                continue;
            if (!Involves(rel, selectedHeroId))
                continue;
            result.Add(rel);
        }
        return result;
    }

    public static string ResolvePartnerName(
        SocialRelationship relationship,
        string selectedHeroId,
        Func<string, string?> findName)
    {
        var partner = PartnerRef(relationship, selectedHeroId);
        var rosterName = findName(partner.HeroId);
        if (!string.IsNullOrWhiteSpace(rosterName))
            return rosterName;
        if (!string.IsNullOrWhiteSpace(partner.Name))
            return partner.Name;
        return partner.HeroId;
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

    private static int LevelOf(SocialRelationship relationship) => relationship.RelationLevel switch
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
        _ => PointsToLevel(TotalScore(relationship.Metrics)),
    };

    public static string FormatNpcConnectionLine(
        SocialRelationship relationship,
        string selectedHeroId,
        Func<string, string?> findName,
        Func<SpecialRelationType, string> roleLabel,
        Func<string, object[], string> text)
    {
        var partnerName = ResolvePartnerName(relationship, selectedHeroId, findName);
        var score = TotalScore(relationship.Metrics);
        var level = LevelOf(relationship);
        var relation = relationship.SpecialRole is { } role
            ? roleLabel(role)
            : relationship.KinshipKind is { } kinship
                ? text($"kinship.{kinship}", Array.Empty<object>())
                : level < 0
                    ? text("HOSTILE", Array.Empty<object>())
                    : text($"level.{Math.Clamp(level, -6, 7)}", Array.Empty<object>());
        if (level < 0)
        {
            var tierName = text($"level.{Math.Clamp(level, -6, 7)}", Array.Empty<object>());
            return text("lookup.npcConnectionTier", new object[] { partnerName, relation, tierName, level, score });
        }
        return text("lookup.npcConnection", new object[] { partnerName, relation, score });
    }

    public static string RenderDetail(
        HeroRef selected,
        string? playerId,
        bool isCrush,
        SocialJournal? data,
        string? status,
        Func<string, string?> findName,
        Func<SpecialRelationType, string> roleLabel,
        Func<string, object[], string> text,
        Func<SocialEvent, string> eventLine)
    {
        var sb = new StringBuilder();
        var header = isCrush ? $"{selected.Name}  ·  {text("crush.badge", Array.Empty<object>())}" : selected.Name;
        sb.Append(header);

        if (status != null)
        {
            sb.Append("\n\n").Append(status);
        }
        else if (data != null)
        {
            sb.Append("\n\n").Append(text("lookup.npcConnections", Array.Empty<object>()));
            var visibleConnections = FilterVisibleConnections(data.Relationships, selected.HeroId);
            if (visibleConnections.Count == 0)
            {
                sb.Append('\n').Append(text("lookup.noNpcConnections", Array.Empty<object>()));
            }
            else
            {
                var shown = Math.Min(MaxNpcConnections, visibleConnections.Count);
                for (var i = 0; i < shown; i++)
                {
                    sb.Append('\n').Append(FormatNpcConnectionLine(
                        visibleConnections[i],
                        selected.HeroId,
                        findName,
                        roleLabel,
                        text));
                }
                var remaining = visibleConnections.Count - shown;
                if (remaining > 0)
                    sb.Append('\n').Append(text("lookup.moreNpcConnections", new object[] { remaining }));
            }
        }

        var events = data?.RecentEvents ?? Array.Empty<SocialEvent>();
        if (events.Count > 0)
        {
            sb.Append("\n\n").Append(text("lookup.recentEvents", Array.Empty<object>()));
            var shownEvents = Math.Min(MaxRecentEvents, events.Count);
            for (var i = 0; i < shownEvents; i++)
                sb.Append('\n').Append(eventLine(events[i]));
        }

        return sb.ToString();
    }

    private static bool Involves(SocialRelationship rel, string heroId) =>
        rel.HeroA.HeroId == heroId || rel.HeroB.HeroId == heroId;

    private static HeroRef PartnerRef(SocialRelationship rel, string selectedHeroId) =>
        rel.HeroA.HeroId == selectedHeroId ? rel.HeroB : rel.HeroA;
}
