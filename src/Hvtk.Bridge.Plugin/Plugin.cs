using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Lifecycle;
using Hvtk.Bridge.Sync;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop;

namespace Hvtk.Bridge.Game;

[BepInPlugin(Id, "HVTK Hero Social Bridge", "1.0.0")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "io.github.hvtklab.hero-social-bridge";
    private static WorldLifecycleCoordinator? active;
    private BridgeConnection? connection;

    public static SocialSession? ActiveSocialSession => active?.ActiveSocialSession;

    public override void Load()
    {
        // TKManager lists BasePlugin.Config entries. Read developer overrides separately.
        var settings = new ConfigFile(Config.ConfigFilePath, false) { SaveOnConfigSet = false };
        if (!settings.Bind("Bridge", "Enabled", true, "Connect this game to the local Hero AI server.").Value)
            return;
        if (!GameVersionInterop.IsSupported())
        {
            Log.LogWarning("The installed game interop version has no verified Social Bridge bindings.");
            return;
        }
        var port = settings.Bind("Bridge", "Port", 18420, "Local Hero AI server port.").Value;
        var scenario = settings.Bind("Campaign", "ScenarioId", "", "Use the game's scenario ID by default.");
        var branch = settings.Bind("Campaign", "BranchId", "", "Optional identifier for otherwise identical campaigns.");
        connection = new BridgeConnection(port, message => Log.LogInfo(message));
        SimulationSettingsBinder.Bind(Config, connection);
        var loadingMetadata = Task.Run(() => GameMetadataReader.Read(Paths.GameRootPath, message => Log.LogWarning(message)));
        active = new WorldLifecycleCoordinator(connection, scenario, branch, loadingMetadata, Log);

        GameVersionInterop.Install(new Harmony(Id), Log, active.Frame, active.SaveLoaded, active.ReportBattle);
    }

    public override bool Unload()
    {
        var previous = active;
        active = null;
        GameVersionInterop.Uninstall(new Harmony(Id));
        previous?.LeaveWorld();
        connection?.Dispose();
        return true;
    }
}
