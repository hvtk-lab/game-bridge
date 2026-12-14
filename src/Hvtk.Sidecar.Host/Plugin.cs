using Hvtk.Bridge.Sidecar;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;

namespace Hvtk.Sidecar.Host;

[BepInPlugin(Id, "HVTK Sidecar Host", "1.0.0")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "io.github.hvtklab.hero-sidecar-host";
    private const string BridgeConfigId = "io.github.hvtklab.hero-social-bridge";

    private SidecarSupervisor? supervisor;
    private EventHandler? processExitHandler;

    public override void Load()
    {
        var bridgeConfigPath = Path.Combine(Paths.ConfigPath, BridgeConfigId + ".cfg");
        var settings = new ConfigFile(bridgeConfigPath, false) { SaveOnConfigSet = false };
        if (!settings.Bind("Bridge", "Enabled", true, "Connect this game to the local Hero AI server.").Value)
            return;

        var port = settings.Bind("Bridge", "Port", 18420, "Local Hero AI server port.").Value;
        var configuredLauncher = settings.Bind("Sidecar", "LauncherPath", "", "Optional path to hero-ai-server.bat.").Value;
        var databasePath = settings.Bind("Sidecar", "DatabasePath", "", "Optional SQLite database path.").Value;

        var launcherPath = ResolveLauncherPath(configuredLauncher);
        supervisor = new SidecarSupervisor(
            port,
            launcherPath,
            string.IsNullOrWhiteSpace(databasePath) ? null : databasePath,
            message => Log.LogInfo(message));

        processExitHandler = (_, _) => StopSupervisor();
        AppDomain.CurrentDomain.ProcessExit += processExitHandler;
        supervisor.Start();
    }

    public override bool Unload()
    {
        StopSupervisor();
        return true;
    }

    private void StopSupervisor()
    {
        if (processExitHandler != null)
        {
            AppDomain.CurrentDomain.ProcessExit -= processExitHandler;
            processExitHandler = null;
        }
        Interlocked.Exchange(ref supervisor, null)?.Dispose();
    }

    internal static string? ResolveLauncherPath(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
            return Path.GetFullPath(configuredPath);

        var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(assemblyDir))
        {
            candidates.Add(Path.Combine(assemblyDir, "..", "sidecar", "bin", "hero-ai-server.bat"));
            candidates.Add(Path.Combine(assemblyDir, "..", "..", "sidecar", "bin", "hero-ai-server.bat"));
        }
        if (!string.IsNullOrWhiteSpace(Paths.GameRootPath))
            candidates.Add(Path.Combine(Paths.GameRootPath, "sidecar", "bin", "hero-ai-server.bat"));

        foreach (var candidate in candidates)
        {
            var full = Path.GetFullPath(candidate);
            if (File.Exists(full))
                return full;
        }
        return candidates.Count > 0 ? Path.GetFullPath(candidates[0]) : null;
    }
}
