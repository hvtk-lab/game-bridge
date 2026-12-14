using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace Hvtk.Bridge.Game.Interop;

internal static class GameVersionInterop
{
    private const string SupportedGameHash = "862f9bcd62ae301e035e7df8e2a14935";

    private static Action? frame;
    private static Action<bool>? loaded;
    private static Action<BattleInterop?, int>? report;

    public static bool IsSupported()
    {
        var path = Path.Combine(Paths.BepInExRootPath, "interop", "assembly-hash.txt");
        return File.Exists(path) && File.ReadAllText(path).Trim() == SupportedGameHash;
    }

    public static void Install(Harmony harmony, ManualLogSource log, Action onFrame,
        Action<bool> onLoaded, Action<BattleInterop?, int> onBattle)
    {
        Type[] battleArguments = { typeof(BKEDHFGELMK), typeof(int) };
        frame = onFrame;
        loaded = onLoaded;
        report = onBattle;
        Patch(typeof(EventSystem), "Update", Type.EmptyTypes, nameof(FramePostfix));
        Patch(typeof(Wa_Controller), nameof(Wa_Controller.EndWar), new[] { typeof(int) }, nameof(EndWarPrefix), prefix: true);
        Patch(typeof(Wa_BattleFieldCtrl), nameof(Wa_BattleFieldCtrl.SetEndWarInfo), battleArguments, nameof(BattleEndPostfix));
        Patch(typeof(Wa_BattleFieldRoundCtrl), nameof(Wa_BattleFieldRoundCtrl.SetEndWarInfo), battleArguments, nameof(BattleEndPostfix));
        Patch(typeof(BKEDHFGELMK), nameof(BKEDHFGELMK.OGKPFMILMOF), new[] { typeof(int), typeof(bool) }, nameof(MapBattleEndPrefix), prefix: true);
        Patch(typeof(PFGMMOAKHML), nameof(PFGMMOAKHML.EEHOLPAEBDE), new[] { typeof(int) }, nameof(LoadPostfix));

        void Patch(Type type, string method, Type[] args, string hook, bool prefix = false)
        {
            var original = AccessTools.Method(type, method, args);
            if (original == null)
            {
                log.LogWarning($"Social Bridge hook unavailable: {type.Name}.{method}");
                return;
            }
            var callback = new HarmonyMethod(typeof(GameVersionInterop), hook);
            harmony.Patch(original, prefix: prefix ? callback : null, postfix: prefix ? null : callback);
            if (hook is nameof(FramePostfix) or nameof(LoadPostfix))
                log.LogInfo($"Social Bridge hook installed: {type.Name}.{method}");
        }
    }

    public static void Uninstall(Harmony harmony)
    {
        frame = null;
        loaded = null;
        report = null;
        harmony.UnpatchSelf();
    }

    private static void FramePostfix() => frame?.Invoke();
    private static void LoadPostfix(bool __result) => loaded?.Invoke(__result);
    private static void EndWarPrefix(int __0) => Report(Wa_Controller.m_warInfo, __0);
    private static void BattleEndPostfix(BKEDHFGELMK __0, int __1) => Report(__0, __1);
    private static void MapBattleEndPrefix(BKEDHFGELMK __instance, int __0) => Report(__instance, __0);

    private static void Report(BKEDHFGELMK? battle, int winner) =>
        report?.Invoke(battle == null ? null : new BattleInterop(battle), winner);
}
