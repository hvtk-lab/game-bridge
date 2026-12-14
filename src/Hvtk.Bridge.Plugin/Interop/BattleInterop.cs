namespace Hvtk.Bridge.Game.Interop;

internal sealed class BattleInterop
{
    private readonly BKEDHFGELMK battle;

    public BattleInterop(BKEDHFGELMK battle) => this.battle = battle;

    public IntPtr Pointer => battle.Pointer;
    public int SideCount => battle.OPOIPLDFIGC?.Length ?? 0;
    public string? CityId => battle.OMPCBHNDCGN?.GNBJMIDPNMF;
    public string CityName => battle.OMPCBHNDCGN?.JMJGHPPALCM(false) ?? "Battlefield";

    public IEnumerable<(int Side, HashSet<string> Ids)> Participants()
    {
        var sides = battle.OPOIPLDFIGC;
        for (var side = 0; side < sides.Length; side++)
        {
            var roster = sides[side];
            if (roster == null || roster.Count < 2)
                continue;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < roster.Count; i++)
                if (HeroInterop.Eligible(roster[i]) && !string.IsNullOrWhiteSpace(roster[i].GNBJMIDPNMF))
                    ids.Add(roster[i].GNBJMIDPNMF);
            if (ids.Count >= 2)
                yield return (side, ids);
        }
    }
}
