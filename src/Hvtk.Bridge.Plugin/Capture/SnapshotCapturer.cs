using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

internal sealed class SnapshotCapturer
{
    public SnapshotCapturer(GameDate date, List<string> ids) { Date = date; Ids = ids; }
    public GameDate Date { get; }
    private List<string> Ids { get; }
    public List<HeroSnapshot> Heroes { get; } = new();
    public List<(HeroRef Hero, bool InPlayerCircle)> SocialRoster { get; } = new();
    private int index;

    public bool Advance(HeroInterop heroes, string playerId, PlayerHandle player)
    {
        var playerFaction = player.Faction;
        var end = Math.Min(index + 48, Ids.Count);
        while (index < end)
        {
            var id = Ids[index++];
            if (heroes.Snapshot(id, playerId) is { } snapshot)
            {
                Heroes.Add(snapshot);
                if (id != playerId)
                    SocialRoster.Add((new HeroRef(id, snapshot.Name, snapshot.FactionId),
                        HeroInterop.IsInPlayerCircle(snapshot, playerFaction)));
            }
        }
        return index == Ids.Count;
    }
}
