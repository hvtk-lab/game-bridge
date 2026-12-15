using Hvtk.Bridge.Wire;
using System.Text;

namespace Hvtk.Social.UI;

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
            string playerLine;
            if (status != null)
            {
                playerLine = status;
            }
            else
            {
                var playerRel = FindPlayerRelationship(relationships, playerId, selected.HeroId);
                playerLine = playerRel == null || playerRel.RelationType == HeroRelationType.STRANGER
                    ? text("lookup.noPlayerBond", new object[] { relationLabel(HeroRelationType.STRANGER) })
                    : relationLabel(playerRel.RelationType);
            }
            sb.Append('\n').Append(playerLine);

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
