using Hvtk.Bridge.Wire;
using HeroRecord = COAEICEFHJA;
using NativeBattle = BKEDHFGELMK;

namespace Hvtk.Bridge.Game.Interop.World;

internal sealed class BattleInterop
{
    private readonly NativeBattle battle;

    public BattleInterop(NativeBattle battle) => this.battle = battle;

    public IntPtr Pointer => battle.Pointer;
    public int SideCount => Math.Max(battle.DeployedTeams()?.Length ?? 0, battle.DirectRosters()?.Length ?? 0);
    public string? CityId => battle.City()?.CityId();
    public string CityName => battle.City()?.CityName() ?? "Battlefield";
    public string? BattleName => string.IsNullOrWhiteSpace(battle.BattleName()) ? null : battle.BattleName()!.Trim();

    public IReadOnlyList<BattleSide> CaptureSides(int winner)
    {
        var deployedTeams = battle.DeployedTeams();
        var directRosters = battle.DirectRosters();
        var sideFactions = battle.SideFactions();
        var initialTroops = battle.InitialTroops();
        var remainingTroops = battle.RemainingTroops();
        var sideCount = SideCount;
        var result = new List<BattleSide>(sideCount);

        for (var side = 0; side < sideCount; side++)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string? teamFaction = null;
            var hasDeployedTeams = false;

            if (deployedTeams != null && side < deployedTeams.Length && deployedTeams[side] is { Count: > 0 } teams)
            {
                hasDeployedTeams = true;
                for (var t = 0; t < teams.Count; t++)
                {
                    var team = teams[t];
                    if (team == null) continue;
                    if (teamFaction == null && !string.IsNullOrWhiteSpace(team.m_belongPower))
                        teamFaction = team.m_belongPower.Trim();
                    if (team.m_listHero is { } heroes)
                        AddEligibleHeroIds(heroes, ids);
                }
            }

            // NativeBattle instances are object-pooled and OPOIPLDFIGC (DirectRosters) is not always cleared
            // between battles; only fall back to it when DeployedTeams is absent.
            if (!hasDeployedTeams && directRosters != null && side < directRosters.Length && directRosters[side] is { } roster)
                AddEligibleHeroIds(roster, ids);

            var factionId = sideFactions != null && side < sideFactions.Length && !string.IsNullOrWhiteSpace(sideFactions[side])
                ? sideFactions[side].Trim()
                : teamFaction;
            int? initial = initialTroops != null && side < initialTroops.Length && initialTroops[side] > 0
                ? initialTroops[side]
                : null;
            int? remaining = remainingTroops != null && side < remainingTroops.Length && remainingTroops[side] >= 0
                ? remainingTroops[side]
                : null;

            var ordered = ids.OrderBy(id => id, StringComparer.Ordinal).ToArray();
            result.Add(new BattleSide(factionId, side == winner, ordered, initial, remaining));
        }

        return result;
    }

    private static void AddEligibleHeroIds(Il2CppSystem.Collections.Generic.List<HeroRecord> heroes, HashSet<string> ids)
    {
        for (var i = 0; i < heroes.Count; i++)
            if (HeroInterop.Eligible(heroes[i]) && !string.IsNullOrWhiteSpace(heroes[i].NativeId()))
                ids.Add(heroes[i].NativeId());
    }
}
