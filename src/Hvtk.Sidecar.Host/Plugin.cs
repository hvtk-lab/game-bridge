using Hvtk.Bridge.Sidecar;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;

namespace Hvtk.Sidecar.Host;

public sealed class Plugin
{
    public const string Id = "io.github.hvtklab.hero-sidecar-host";
    private SidecarSupervisor? supervisor;
    private EventHandler? processExitHandler;

    public void Load(ManualLogSource log)
    {
        var environment = SidecarEnvironment.Load(Path.Combine(Paths.ConfigPath, "hvtk.env"));
        var launcherPath = ResolveLauncherPath(environment.LauncherPath);
        supervisor = new SidecarSupervisor(
            environment.Port,
            launcherPath,
            string.IsNullOrWhiteSpace(environment.DatabasePath) ? null : environment.DatabasePath,
            message => log.LogInfo(message));

        processExitHandler = (_, _) => StopSupervisor();
        AppDomain.CurrentDomain.ProcessExit += processExitHandler;
        supervisor.Start();
    }

    public bool Unload()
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
