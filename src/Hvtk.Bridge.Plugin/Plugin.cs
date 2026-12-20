using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Lifecycle;
using Hvtk.Bridge.Sync;
using BepInEx;
using BepInEx.Configuration;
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

    public void Load(ConfigFile config, ManualLogSource log)
    {
        // TKManager lists BasePlugin.Config entries. Read developer overrides separately.
        var settings = new ConfigFile(config.ConfigFilePath, false) { SaveOnConfigSet = false };
        if (!settings.Bind("Bridge", "Enabled", true, "Connect this game to the local Hero AI server.").Value)
            return;
        if (!GameVersionInterop.IsSupported())
        {
            log.LogWarning("The installed game interop version has no verified Social Bridge bindings.");
            return;
        }
        var port = settings.Bind("Bridge", "Port", 18420, "Local Hero AI server port.").Value;
        var scenario = settings.Bind("Campaign", "ScenarioId", "", "Use the game's scenario ID by default.");
        var branch = settings.Bind("Campaign", "BranchId", "", "Optional identifier for otherwise identical campaigns.");
        var skipWeddingCeremony = config.Bind("Ceremonies", "SkipWeddingCeremony", false,
            new ConfigDescription(
                "Skip the native Hold the Wedding mission and grant wedding rewards immediately when accepting an NPC marriage proposal.",
                null, "live"));
        connection = new BridgeConnection(port, message => log.LogInfo(message));
        SimulationSettingsBinder.Bind(config, connection);
        var loadingMetadata = Task.Run(() => GameMetadataReader.Read(Paths.GameRootPath, message => log.LogWarning(message)));
        active = new WorldLifecycleCoordinator(connection, scenario, branch, skipWeddingCeremony, loadingMetadata, log);

        GameVersionInterop.Install(new Harmony(Id), log, active.Frame, active.SaveLoaded, active.ReportBattle);
    }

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
