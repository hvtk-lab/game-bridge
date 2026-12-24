namespace Hvtk.Bridge.Sidecar;

/// <summary>
/// Advanced infra overrides for the local sidecar, resolved with precedence:
/// OS environment variables, then an optional hvtk.env file, then built-in defaults.
/// Pure C# with no BepInEx/Unity dependency so it can be unit-tested directly.
/// </summary>
public sealed class SidecarEnvironment
{
    public const string PortVariable = "HVTK_PORT";
    public const string DevToolsPortVariable = "HVTK_DEVTOOLS_PORT";
    public const string LauncherPathVariable = "HVTK_LAUNCHER_PATH";
    public const string DatabasePathVariable = "HVTK_DB_PATH";
    public const int DefaultPort = 18420;
    public const int DefaultDevToolsPort = 18421;

    private SidecarEnvironment(int port, int devToolsPort, string? launcherPath, string? databasePath)
    {
        Port = port;
        DevToolsPort = devToolsPort;
        LauncherPath = launcherPath;
        DatabasePath = databasePath;
    }

    public int Port { get; }
    public int DevToolsPort { get; }
    public string? LauncherPath { get; }
    public string? DatabasePath { get; }

    public static SidecarEnvironment Load(string? envFilePath) => Load(envFilePath, name => Environment.GetEnvironmentVariable(name));

    internal static SidecarEnvironment Load(string? envFilePath, Func<string, string?> getenv)
    {
        var file = envFilePath != null && File.Exists(envFilePath)
            ? Parse(File.ReadAllText(envFilePath))
            : new Dictionary<string, string>();

        string? Resolve(string name) =>
            !string.IsNullOrWhiteSpace(getenv(name)) ? getenv(name)
            : file.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value
            : null;

        var port = int.TryParse(Resolve(PortVariable), out var parsed) && parsed is > 0 and <= 65535 ? parsed : DefaultPort;
        var devToolsPort = int.TryParse(Resolve(DevToolsPortVariable), out var parsedDevTools) && parsedDevTools is > 0 and <= 65535 ? parsedDevTools : DefaultDevToolsPort;
        return new SidecarEnvironment(port, devToolsPort, Resolve(LauncherPathVariable), Resolve(DatabasePathVariable));
    }

    public static IReadOnlyDictionary<string, string> Parse(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                continue;
            var separator = line.IndexOf('=');
            if (separator <= 0)
                continue;
            var value = line[(separator + 1)..].Trim();
            if (value.Length >= 2 && value[0] == value[^1] && value[0] is '"' or '\'')
                value = value[1..^1];
            values[line[..separator].Trim()] = value;
        }
        return values;
    }
}
