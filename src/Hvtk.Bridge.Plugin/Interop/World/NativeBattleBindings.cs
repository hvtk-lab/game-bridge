using Il2CppInterop.Runtime.InteropTypes.Arrays;
using HeroRecord = COAEICEFHJA;
using NativeBattle = BKEDHFGELMK;
using NativeCity = DPEPLODJFLG;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeBattleBindings
{
    public static Il2CppReferenceArray<Il2CppSystem.Collections.Generic.List<Wo_DeployTeamCtrl>> DeployedTeams(this NativeBattle battle) =>
        battle.CAEGJINKHHG;

    public static Il2CppReferenceArray<Il2CppSystem.Collections.Generic.List<HeroRecord>> DirectRosters(this NativeBattle battle) =>
        battle.OPOIPLDFIGC;

    public static NativeCity City(this NativeBattle battle) => battle.OMPCBHNDCGN;

    public static string? BattleName(this NativeBattle battle) => battle.DJCAONNAOAG;

    public static Il2CppStringArray? SideFactions(this NativeBattle battle) => battle.MALCGFIEDGL;

    public static Il2CppStructArray<int>? InitialTroops(this NativeBattle battle) => battle.NNHNNPFJPMO;

    public static Il2CppStructArray<int>? RemainingTroops(this NativeBattle battle) => battle.CMHBAAEHCPF;
}
