using Hvtk.Bridge.Wire;
using System.Text;

namespace Hvtk.Social.UI.Formatting;

internal static class LookupDetailFormatter
{
    internal const int MaxNpcConnections = 6;
    internal const int MaxRecentEvents = 2;

    public static SocialRelationship? FindPlayerRelationship(
        IReadOnlyList<SocialRelationship> relationships,
        string? playerId,
        string selectedHeroId)
    {
        if (string.IsNullOrEmpty(playerId) || selectedHeroId == playerId)
            return null;

        for (var i = 0; i < relationships.Count; i++)
        {
            var rel = relationships[i];
            if (IsPair(rel, playerId, selectedHeroId))
                return rel;
        }
        return null;
    }

    public static IReadOnlyList<SocialRelationship> FilterNpcConnections(
        IReadOnlyList<SocialRelationship> relationships,
        string? playerId,
        string selectedHeroId)
    {
        var result = new List<SocialRelationship>();
        for (var i = 0; i < relationships.Count; i++)
        {
            var rel = relationships[i];
            if (rel.RelationType == HeroRelationType.STRANGER)
                continue;
            if (!Involves(rel, selectedHeroId))
                continue;
            var partnerId = PartnerRef(rel, selectedHeroId).HeroId;
            if (!string.IsNullOrEmpty(playerId) && partnerId == playerId)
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
        "BLOOD_FEUD" => -6,
        "MORTAL_ENEMIES" => -5,
        "BITTER_ENEMIES" => -4,
        "ANTAGONISTIC" => -3,
        "GRUDGE" => -2,
        "AT_ODDS" => -1,
        "UNACQUAINTED" => 0,
        "ACQUAINTED" => 1,
        "FRIEND" => 2,
        "GOOD_FRIEND" => 3,
        "BEST_FRIEND" => 4,
        "BONDED" => 5,
        "KINDRED" => 6,
        "LIFEBOUND" => 7,
        _ => PointsToLevel(TotalScore(relationship.Metrics)),
    };

    public static string FormatLevelTier(int level, Func<string, object[], string> text)
    {
        var tierName = text($"level.{Math.Clamp(level, -6, 7)}", Array.Empty<object>());
        return text("lookup.relationshipLevel", new object[] { tierName, level });
    }

    public static string FormatNpcConnectionLine(
        SocialRelationship relationship,
        string selectedHeroId,
        Func<string, string?> findName,
        Func<HeroRelationType, string> relationLabel,
        Func<string, object[], string> text)
    {
        var partnerName = ResolvePartnerName(relationship, selectedHeroId, findName);
        var relation = relationLabel(relationship.RelationType);
        var score = TotalScore(relationship.Metrics);
        var level = LevelOf(relationship);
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
        RelationMetrics? nativeMetrics,
        Func<string, string?> findName,
        Func<HeroRelationType, string> relationLabel,
        Func<string, object[], string> text,
        Func<SocialEvent, string> eventLine)
    {
        var sb = new StringBuilder();
        var header = isCrush ? $"{selected.Name}  ·  {text("crush.badge", Array.Empty<object>())}" : selected.Name;
        sb.Append(header);

        sb.Append("\n\n").Append(text("lookup.withPlayer", Array.Empty<object>()));
        var isSelf = !string.IsNullOrEmpty(playerId) && selected.HeroId == playerId;
        if (isSelf)
        {
            sb.Append('\n').Append(text("lookup.self", Array.Empty<object>()));
        }
        else
        {
            var relationships = data?.Relationships ?? Array.Empty<SocialRelationship>();
            SocialRelationship? playerRel = null;
            string playerLine;
            if (status != null)
            {
                playerLine = status;
            }
            else
            {
                playerRel = FindPlayerRelationship(relationships, playerId, selected.HeroId);
                playerLine = playerRel == null || playerRel.RelationType == HeroRelationType.STRANGER
                    ? text("lookup.noPlayerBond", new object[] { relationLabel(HeroRelationType.STRANGER) })
                    : relationLabel(playerRel.RelationType);
            }
            sb.Append('\n').Append(playerLine);

            if (nativeMetrics != null)
            {
                var score = TotalScore(nativeMetrics);
                sb.Append('\n').Append(FormatLevelTier(PointsToLevel(score), text));
            }
            else if (status == null && playerRel != null)
            {
                var level = LevelOf(playerRel);
                sb.Append('\n').Append(FormatLevelTier(level, text));
            }

            var points = nativeMetrics == null
                ? text("noMetrics", Array.Empty<object>())
                : text("metrics", new object[]
                {
                    TotalScore(nativeMetrics),
                    nativeMetrics.Favor,
                    nativeMetrics.Respect,
                    nativeMetrics.Gratitude,
                    nativeMetrics.Approval,
                });
            sb.Append('\n').Append(points);
        }

        if (status == null && data != null)
        {
            sb.Append("\n\n").Append(text("lookup.npcConnections", Array.Empty<object>()));
            var npcConnections = FilterNpcConnections(data.Relationships, playerId, selected.HeroId);
            if (npcConnections.Count == 0)
            {
                sb.Append('\n').Append(text("lookup.noNpcConnections", Array.Empty<object>()));
            }
            else
            {
                var shown = Math.Min(MaxNpcConnections, npcConnections.Count);
                for (var i = 0; i < shown; i++)
                {
                    sb.Append('\n').Append(FormatNpcConnectionLine(
                        npcConnections[i],
                        selected.HeroId,
                        findName,
                        relationLabel,
                        text));
                }
                var remaining = npcConnections.Count - shown;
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

    private static bool IsPair(SocialRelationship rel, string heroA, string heroB) =>
        (rel.HeroA.HeroId == heroA && rel.HeroB.HeroId == heroB) ||
        (rel.HeroA.HeroId == heroB && rel.HeroB.HeroId == heroA);

    private static HeroRef PartnerRef(SocialRelationship rel, string selectedHeroId) =>
        rel.HeroA.HeroId == selectedHeroId ? rel.HeroB : rel.HeroA;
}
