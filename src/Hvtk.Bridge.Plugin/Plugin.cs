using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Lifecycle;
using Hvtk.Bridge.Sidecar;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop.World;

namespace Hvtk.Bridge.Game;

public sealed class Plugin
{
    public const string Id = "io.github.hvtklab.hero-social-bridge";
    private static WorldLifecycleCoordinator? active;
    private BridgeConnection? connection;

    public static SocialSession? ActiveSocialSession => active?.ActiveSocialSession;

    public void Load(ManualLogSource log)
    {
        if (!GameVersionInterop.IsSupported())
        {
            log.LogWarning("The installed game interop version has no verified Social Bridge bindings.");
            return;
        }
        var port = SidecarEnvironment.Load(Path.Combine(Paths.ConfigPath, "hvtk.env")).Port;
        connection = new BridgeConnection(port, message => log.LogInfo(message));
        var loadingMetadata = Task.Run(() => GameMetadataReader.Read(Paths.GameRootPath, message => log.LogWarning(message)));
        active = new WorldLifecycleCoordinator(connection, loadingMetadata, log);

        GameVersionInterop.Install(new Harmony(Id), log, active.Frame, active.SaveLoaded, active.ReportBattle);
    }

    public void SetSocialSettings(SocialSettings settings) => connection?.SetSocialSettings(settings);

    public bool Unload()
    {
        var previous = active;
        active = null;
        GameVersionInterop.Uninstall(new Harmony(Id));
        previous?.LeaveWorld();
        connection?.Dispose();
        return true;
    }
}
