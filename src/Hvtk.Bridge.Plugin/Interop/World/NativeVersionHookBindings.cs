using Hvtk.Bridge.Game.Interop.Runtime;
using UnityEngine.EventSystems;
using NativeBattle = BKEDHFGELMK;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeVersionHookBindings
{
    public static readonly NativeMethodBinding FrameUpdate = new(typeof(EventSystem), "Update");

    // Both AI map battles and player tactical battles (Wa_BattleFieldCtrl / Wa_BattleFieldRoundCtrl)
    // converge on NativeBattle.OGKPFMILMOF(winnerSide, bool) with the canonical side index (0 or 1).
    public static readonly NativeMethodBinding MapBattleEnd = new(
        typeof(NativeBattle), nameof(NativeBattle.OGKPFMILMOF), typeof(int), typeof(bool));
}
