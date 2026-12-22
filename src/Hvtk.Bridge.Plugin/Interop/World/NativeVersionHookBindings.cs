using Hvtk.Bridge.Game.Interop.Runtime;
using UnityEngine.EventSystems;
using NativeBattle = BKEDHFGELMK;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeVersionHookBindings
{
    public static readonly NativeMethodBinding FrameUpdate = new(typeof(EventSystem), "Update");

    public static readonly NativeMethodBinding EndWar = new(
        typeof(Wa_Controller), nameof(Wa_Controller.EndWar), typeof(int));

    public static readonly NativeMethodBinding BattleFieldEnd = new(
        typeof(Wa_BattleFieldCtrl), nameof(Wa_BattleFieldCtrl.SetEndWarInfo), typeof(NativeBattle), typeof(int));

    public static readonly NativeMethodBinding BattleFieldRoundEnd = new(
        typeof(Wa_BattleFieldRoundCtrl), nameof(Wa_BattleFieldRoundCtrl.SetEndWarInfo), typeof(NativeBattle), typeof(int));

    public static readonly NativeMethodBinding MapBattleEnd = new(
        typeof(NativeBattle), nameof(NativeBattle.OGKPFMILMOF), typeof(int), typeof(bool));
}
