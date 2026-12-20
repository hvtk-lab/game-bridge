using HeroRecord = COAEICEFHJA;
using NativeBattle = BKEDHFGELMK;

namespace Hvtk.Bridge.Game.Interop.World;

internal sealed class BattleInterop
{
    private readonly NativeBattle battle;

    public BattleInterop(NativeBattle battle) => this.battle = battle;

    public IntPtr Pointer => battle.Pointer;
    public int SideCount => Math.Max(battle.CAEGJINKHHG?.Length ?? 0, battle.OPOIPLDFIGC?.Length ?? 0);
    public string? CityId => battle.OMPCBHNDCGN?.GNBJMIDPNMF;
    public string CityName => battle.OMPCBHNDCGN?.JMJGHPPALCM(false) ?? "Battlefield";

    public IEnumerable<(int Side, HashSet<string> Ids)> Participants()
    {
        var deployedTeams = battle.CAEGJINKHHG;
        var directRosters = battle.OPOIPLDFIGC;
        var sideCount = SideCount;
        for (var side = 0; side < sideCount; side++)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (deployedTeams != null && side < deployedTeams.Length && deployedTeams[side] is { } teams)
            {
                for (var t = 0; t < teams.Count; t++)
                {
                    if (teams[t]?.m_listHero is not { } heroes)
                        continue;
                    AddEligibleHeroIds(heroes, ids);
                }
            }
            if (directRosters != null && side < directRosters.Length && directRosters[side] is { } roster)
                AddEligibleHeroIds(roster, ids);
            if (ids.Count >= 2)
                yield return (side, ids);
        }
    }

    private static void AddEligibleHeroIds(Il2CppSystem.Collections.Generic.List<HeroRecord> heroes, HashSet<string> ids)
    {
        for (var i = 0; i < heroes.Count; i++)
            if (HeroInterop.Eligible(heroes[i]) && !string.IsNullOrWhiteSpace(heroes[i].NativeId()))
                ids.Add(heroes[i].NativeId());
    }
}
