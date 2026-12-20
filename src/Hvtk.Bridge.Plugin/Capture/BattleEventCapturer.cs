using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

internal sealed class BattleEventCapturer
{
    private readonly HashSet<(IntPtr Pointer, GameDate Date, int Side)> reportedBattles = new();

    public void Clear() => reportedBattles.Clear();

    public void Prune(GameDate date) =>
        reportedBattles.RemoveWhere(battle => battle.Date.GameDay < date.GameDay - 1);

    public IEnumerable<BattleEnded> Capture(BattleInterop? battle, int winner, IntPtr playerPointer, GameDate? observedDate)
    {
        if (battle == null ||
            battle.Pointer == IntPtr.Zero || winner < 0 || winner >= battle.SideCount || WorldInterop.Date() is not { } date)
            yield break;
        if (WorldInterop.Player?.Pointer != playerPointer || (observedDate != null && date.GameDay < observedDate.GameDay))
            yield break;
        foreach (var (side, ids) in battle.Participants())
        {
            if (!reportedBattles.Add((battle.Pointer, date, side)))
                continue;
            yield return new BattleEnded(date, battle.CityId, battle.CityName,
                side == winner, ids.OrderBy(id => id, StringComparer.Ordinal).ToArray());
        }
    }
}
