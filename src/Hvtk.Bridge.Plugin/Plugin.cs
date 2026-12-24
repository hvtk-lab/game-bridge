using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Lifecycle;
using Hvtk.Bridge.Sidecar;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop.World;
#if HVTK_DEVTOOLS
using Hvtk.Bridge.Game.DevTools;
#endif

namespace Hvtk.Bridge.Game;

public sealed class Plugin
{
    public const string Id = "io.github.hvtklab.hero-social-bridge";
    private static WorldLifecycleCoordinator? active;
    private BridgeConnection? connection;
#if HVTK_DEVTOOLS
    private DevToolsServer? devTools;
#endif

    public static SocialSession? ActiveSocialSession => active?.ActiveSocialSession;

    public void Load(ManualLogSource log)
    {
        if (!GameVersionInterop.IsSupported())
        {
            log.LogWarning("The installed game interop version has no verified Social Bridge bindings.");
            return;
        }
        var environment = SidecarEnvironment.Load(Path.Combine(Paths.ConfigPath, "hvtk.env"));
        connection = new BridgeConnection(environment.Port, message => log.LogInfo(message));
        var loadingMetadata = Task.Run(() => GameMetadataReader.Read(Paths.GameRootPath, message => log.LogWarning(message)));
        active = new WorldLifecycleCoordinator(connection, loadingMetadata, log);
#if HVTK_DEVTOOLS
        var coordinator = active;
        devTools = new DevToolsServer(environment.DevToolsPort, coordinator.DevToolsQueue,
            coordinator.DevToolsHealth, coordinator.DevToolsRoster, message => log.LogInfo(message));
        devTools.Start();
#endif

        GameVersionInterop.Install(new Harmony(Id), log, active.Frame, active.SaveLoaded, active.ReportBattle);
    }

    public void SetSocialSettings(SocialSettings settings) => connection?.SetSocialSettings(settings);

    public bool Unload()
    {
        var previous = active;
        active = null;
        GameVersionInterop.Uninstall(new Harmony(Id));
        previous?.LeaveWorld();
#if HVTK_DEVTOOLS
        devTools?.Dispose();
        devTools = null;
#endif
        connection?.Dispose();
        return true;
    }
}
