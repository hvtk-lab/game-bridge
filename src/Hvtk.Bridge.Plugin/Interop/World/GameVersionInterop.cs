using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.EventSystems;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using NativeBattle = BKEDHFGELMK;
using SaveLoadController = PFGMMOAKHML;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class GameVersionInterop
{
    private const string SupportedGameHash = "862f9bcd62ae301e035e7df8e2a14935";

    private static Action? frame;
    private static Action<bool>? loaded;
    private static Action<BattleInterop?, int>? report;

    public static HookHealthSummary LastHookHealth { get; private set; } = HookHealthSummary.Empty;

    public static bool IsSupported()
    {
        var path = Path.Combine(Paths.BepInExRootPath, "interop", "assembly-hash.txt");
        return File.Exists(path) && File.ReadAllText(path).Trim() == SupportedGameHash;
    }

    public static void Install(Harmony harmony, ManualLogSource log, Action onFrame,
        Action<bool> onLoaded, Action<BattleInterop?, int> onBattle)
    {
        Type[] battleArguments = { typeof(NativeBattle), typeof(int) };
        frame = onFrame;
        loaded = onLoaded;
        report = onBattle;
        var missing = new List<string>();
        var frameReady = Patch(typeof(EventSystem), "Update", Type.EmptyTypes, nameof(FramePostfix));
        var battleHooks = 0;
        if (Patch(typeof(Wa_Controller), nameof(Wa_Controller.EndWar), new[] { typeof(int) }, nameof(EndWarPrefix), prefix: true))
            battleHooks++;
        if (Patch(typeof(Wa_BattleFieldCtrl), nameof(Wa_BattleFieldCtrl.SetEndWarInfo), battleArguments, nameof(BattleEndPostfix)))
            battleHooks++;
        if (Patch(typeof(Wa_BattleFieldRoundCtrl), nameof(Wa_BattleFieldRoundCtrl.SetEndWarInfo), battleArguments, nameof(BattleEndPostfix)))
            battleHooks++;
        if (Patch(typeof(NativeBattle), nameof(NativeBattle.OGKPFMILMOF), new[] { typeof(int), typeof(bool) }, nameof(MapBattleEndPrefix), prefix: true))
            battleHooks++;
        var loadReady = Patch(typeof(SaveLoadController), nameof(SaveLoadController.EEHOLPAEBDE), new[] { typeof(int) }, nameof(LoadPostfix));
        if (IsSupported())
        {
            PlayerSwornBondInterop.Install(harmony, log);
            PlayerRomanceHooks.Install(harmony, log);
            SwornBondSaveInterop.Install(harmony, log);
        }

        LastHookHealth = new HookHealthSummary(
            IsSupported(),
            frameReady,
            loadReady,
            battleHooks,
            4,
            missing.AsReadOnly());

        if (LastHookHealth.AllHooksReady)
            log.LogInfo($"Social Bridge startup interop: {LastHookHealth.FormatStartupSummary()}");
        else
            log.LogWarning($"Social Bridge startup interop degraded: {LastHookHealth.FormatStartupSummary()}");

        bool Patch(Type type, string method, Type[] args, string hook, bool prefix = false)
        {
            var original = AccessTools.Method(type, method, args);
            if (original == null)
            {
                missing.Add($"{type.Name}.{method}");
                log.LogWarning($"Social Bridge hook unavailable: {type.Name}.{method}");
                return false;
            }
            var callback = new HarmonyMethod(typeof(GameVersionInterop), hook);
            harmony.Patch(original, prefix: prefix ? callback : null, postfix: prefix ? null : callback);
            if (hook is nameof(FramePostfix) or nameof(LoadPostfix))
                log.LogInfo($"Social Bridge hook installed: {type.Name}.{method}");
            return true;
        }
    }

    public static void Uninstall(Harmony harmony)
    {
        frame = null;
        loaded = null;
        report = null;
        PlayerSwornBondInterop.Reset();
        PlayerRomanceBondInterop.Reset();
        SwornBondSaveInterop.Reset();
        LastHookHealth = HookHealthSummary.Empty;
        harmony.UnpatchSelf();
    }

    private static void FramePostfix() => frame?.Invoke();
    private static void LoadPostfix(bool __result)
    {
        SwornBondSaveInterop.FinishLoad(__result);
        loaded?.Invoke(__result);
    }
    private static void EndWarPrefix(int __0) => Report(Wa_Controller.m_warInfo, __0);
    private static void BattleEndPostfix(NativeBattle __0, int __1) => Report(__0, __1);
    private static void MapBattleEndPrefix(NativeBattle __instance, int __0) => Report(__instance, __0);

    private static void Report(NativeBattle? battle, int winner) =>
        report?.Invoke(battle == null ? null : new BattleInterop(battle), winner);
}
