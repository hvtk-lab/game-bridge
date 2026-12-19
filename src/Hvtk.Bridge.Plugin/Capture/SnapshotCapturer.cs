using Hvtk.Bridge.Game.Interop;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

internal sealed class SnapshotCapturer
{
    public SnapshotCapturer(GameDate date, List<string> ids) { Date = date; Ids = ids; }
    public GameDate Date { get; }
    private List<string> Ids { get; }
    public List<HeroSnapshot> Heroes { get; } = new();
    public List<(HeroRef Hero, bool InPlayerCircle)> SocialRoster { get; } = new();
    private readonly HashSet<string> capturedIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> referencedIds = new(StringComparer.Ordinal);
    private HeroInterop? heroes;
    private int index;

    public bool Advance(HeroInterop heroes, string playerId, PlayerHandle player)
    {
        this.heroes = heroes;
        var playerFaction = player.Faction;
        var end = Math.Min(index + 48, Ids.Count);
        while (index < end)
        {
            var id = Ids[index++];
            if (heroes.Snapshot(id, playerId) is { } snapshot)
            {
                Heroes.Add(snapshot);
                capturedIds.Add(id);
                if (snapshot.NativeSocial is { } social)
                {
                    if (social.OutgoingLevels != null)
                        foreach (var partner in social.OutgoingLevels.Keys)
                            referencedIds.Add(partner);
                    foreach (var partner in social.RolesByPartner?.Keys ?? Array.Empty<string>())
                        referencedIds.Add(partner);
                }
                if (id != playerId)
                    SocialRoster.Add((new HeroRef(id, snapshot.Name, snapshot.FactionId),
                        HeroInterop.IsInPlayerCircle(snapshot, playerFaction)));
            }
        }
        return index == Ids.Count;
    }

    // Names for referenced partners that are not captured snapshots (for example children
    // outside the eligible roster). Roster names take precedence on the server side.
    public IReadOnlyDictionary<string, string> PartnerNames()
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        if (heroes == null)
            return names;
        foreach (var partner in referencedIds)
        {
            if (capturedIds.Contains(partner))
                continue;
            if (heroes.PartnerName(partner) is { } name)
                names[partner] = name;
        }
        return names;
    }
}
