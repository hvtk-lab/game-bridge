using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

internal sealed class BattleEventCapturer
{
    private readonly HashSet<(IntPtr Pointer, GameDate Date)> reportedBattles = new();

    public void Clear() => reportedBattles.Clear();

    public void Prune(GameDate date) =>
        reportedBattles.RemoveWhere(battle => battle.Date.GameDay < date.GameDay - 1);

    public IEnumerable<BattleEnded> Capture(
        BattleInterop? battle,
        int winner,
        IntPtr playerPointer,
        GameDate? observedDate)
    {
        if (battle == null || battle.Pointer == IntPtr.Zero || winner < 0 || winner >= battle.SideCount)
            yield break;
        if (WorldInterop.Date() is not { } date || WorldInterop.Player?.Pointer != playerPointer)
            yield break;
        if (observedDate != null && date.GameDay < observedDate.GameDay)
            yield break;

        var sides = battle.CaptureSides(winner);
        var uniqueParticipants = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < sides.Count; i++)
        {
            var sideIds = sides[i].ParticipantIds;
            for (var j = 0; j < sideIds.Count; j++)
                uniqueParticipants.Add(sideIds[j]);
        }

        // Skip solo skirmishes against generic bandits (< 2 total eligible officers across both sides).
        if (uniqueParticipants.Count < 2)
            yield break;

        // Skip zero-combat withdrawals/retreats where neither side had any troop change.
        if (IsZeroCombat(sides))
            yield break;

        if (!reportedBattles.Add((battle.Pointer, date)))
            yield break;

        BattleSide? winningSide = null;
        for (var i = 0; i < sides.Count; i++)
        {
            if (sides[i].Won)
            {
                winningSide = sides[i];
                break;
            }
        }
        yield return new BattleEnded(
            Date: date,
            CityId: battle.CityId,
            CityName: battle.CityName,
            Won: winningSide != null,
            ParticipantIds: winningSide?.ParticipantIds ?? Array.Empty<string>(),
            BattleName: battle.BattleName,
            Sides: sides);
    }

    private static bool IsZeroCombat(IReadOnlyList<BattleSide> sides)
    {
        var checkedAny = false;
        for (var i = 0; i < sides.Count; i++)
        {
            var side = sides[i];
            if (side.InitialTroops == null || side.RemainingTroops == null)
                return false;
            checkedAny = true;
            if (side.InitialTroops != side.RemainingTroops)
                return false;
        }
        return checkedAny;
    }
}
