using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using NativeBattle = BKEDHFGELMK;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class GameVersionInterop
{
    private static GameVersionCheckResult? cachedSupport;
    private static Action? frame;
    private static Action<bool>? loaded;
    private static Action<BattleInterop?, int>? report;

    public static HookHealthSummary LastHookHealth { get; private set; } = HookHealthSummary.Empty;

    public static bool EnsureSupported(ManualLogSource log)
    {
        var support = CheckSupport();
        if (!support.IsSupported)
        {
            log.LogWarning(
                $"The installed game interop version has no verified Social Bridge bindings " +
                $"(assembly-hash={support.InteropHash ?? "missing"}, expected={GameVersionCheck.SupportedInteropHash}; " +
                $"GameAssembly.dll sha256={support.GameAssemblySha256 ?? "missing"}, expected={GameVersionCheck.SupportedGameAssemblySha256}).");
            return false;
        }
        if (support.Source == GameVersionMatchSource.GameAssemblySha256)
        {
            log.LogInfo(
                $"Social Bridge interop hash differed (found={support.InteropHash ?? "missing"}, expected={GameVersionCheck.SupportedInteropHash}); " +
                $"verified game binary via GameAssembly.dll SHA-256.");
        }
        return true;
    }

    public static bool IsSupported() => CheckSupport().IsSupported;

    private static GameVersionCheckResult CheckSupport() =>
        cachedSupport ??= GameVersionCheck.Evaluate(Paths.BepInExRootPath, Paths.GameRootPath);

    public static void Install(Harmony harmony, ManualLogSource log, Action onFrame,
        Action<bool> onLoaded, Action<BattleInterop?, int> onBattle)
    {
        frame = onFrame;
        loaded = onLoaded;
        report = onBattle;
        var missing = new List<string>();
        var frameReady = Patch(NativeVersionHookBindings.FrameUpdate, nameof(FramePostfix));
        var battleHooks = 0;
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
            1,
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
        cachedSupport = null;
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
    // BHKOIALJDMG (__1 == true) signals an aborted/cancelled war (e.g. empty team / withdrawal without combat).
    private static void MapBattleEndPrefix(NativeBattle __instance, int __0, bool __1)
    {
        if (!__1)
            Report(__instance, __0);
    }

    private static void Report(NativeBattle? battle, int winner) =>
        report?.Invoke(battle == null ? null : new BattleInterop(battle), winner);
}
