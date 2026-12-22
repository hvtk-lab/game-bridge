using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using NativeBattle = BKEDHFGELMK;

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
        frame = onFrame;
        loaded = onLoaded;
        report = onBattle;
        var missing = new List<string>();
        var frameReady = Patch(NativeVersionHookBindings.FrameUpdate, nameof(FramePostfix));
        var battleHooks = 0;
        if (Patch(NativeVersionHookBindings.EndWar, nameof(EndWarPrefix), prefix: true))
            battleHooks++;
        if (Patch(NativeVersionHookBindings.BattleFieldEnd, nameof(BattleEndPostfix)))
            battleHooks++;
        if (Patch(NativeVersionHookBindings.BattleFieldRoundEnd, nameof(BattleEndPostfix)))
            battleHooks++;
        if (Patch(NativeVersionHookBindings.MapBattleEnd, nameof(MapBattleEndPrefix), prefix: true))
            battleHooks++;
        var loadReady = Patch(NativeSaveBindings.LoadSlot, nameof(LoadPostfix));
        if (IsSupported())
        {
            PlayerSwornBondInterop.Install(harmony, log);
            PlayerRomanceBondInterop.Install(harmony, log);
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

        bool Patch(NativeMethodBinding target, string hook, bool prefix = false)
        {
            var original = target.Resolve();
            if (original == null)
            {
                missing.Add($"{target.DeclaringType.Name}.{target.MethodName}");
                log.LogWarning($"Social Bridge hook unavailable: {target.DeclaringType.Name}.{target.MethodName}");
                return false;
            }
            var callback = new HarmonyMethod(typeof(GameVersionInterop), hook);
            harmony.Patch(original, prefix: prefix ? callback : null, postfix: prefix ? null : callback);
            if (hook is nameof(FramePostfix) or nameof(LoadPostfix))
                log.LogInfo($"Social Bridge hook installed: {target.DeclaringType.Name}.{target.MethodName}");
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
