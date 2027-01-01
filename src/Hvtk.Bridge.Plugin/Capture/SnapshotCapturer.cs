using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

internal sealed class SnapshotCapturer
{
    public SnapshotCapturer(GameDate date, List<string> ids, Action<string>? log = null)
    {
        Date = date;
        Ids = ids;
        this.log = log;
    }

    public GameDate Date { get; }
    private List<string> Ids { get; }
    private readonly Action<string>? log;
    public List<HeroSnapshot> Heroes { get; } = new();
    public List<(HeroRef Hero, bool InPlayerCircle)> SocialRoster { get; } = new();
    public Dictionary<string, HeroGender> HeroGenders { get; } = new(StringComparer.Ordinal);
    private int index;

    public bool Advance(HeroInterop heroes, string playerId, PlayerHandle player)
    {
        if (index == 0)
            heroes.BeginSocialCapture(Date.GameDay);
        var playerFaction = player.Faction;
        var end = Math.Min(index + 48, Ids.Count);
        while (index < end)
        {
            var id = Ids[index++];
            try
            {
                var snapshot = heroes.Snapshot(id, playerId);
                if (snapshot == null)
                    continue;
                Heroes.Add(snapshot);
                if (snapshot.Gender != HeroGender.UNKNOWN)
                    HeroGenders[id] = snapshot.Gender;
                SocialRoster.Add((new HeroRef(id, snapshot.Name, snapshot.FactionId),
                    id == playerId || HeroInterop.IsInPlayerCircle(snapshot, playerFaction, playerId)));
            }
            catch (Exception ex)
            {
                // One failing hero never stalls or corrupts the roster
                // capture; the index has already advanced past it.
                log?.Invoke(
                    $"Snapshot capture failed for hero {id}: {ex.GetType().Name}: {ex.Message}");
            }
        }
        if (index < Ids.Count)
            return false;
        heroes.EndSocialCapture();
        return true;
    }
}
