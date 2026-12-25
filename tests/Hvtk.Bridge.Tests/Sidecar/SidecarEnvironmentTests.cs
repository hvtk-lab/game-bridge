using Hvtk.Bridge.Sidecar;
using Xunit;

namespace Hvtk.Bridge.Tests.Sidecar;

public sealed class SidecarEnvironmentTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "hvtk-sidecar-env-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string?> saved = new();

    public SidecarEnvironmentTests()
    {
        Directory.CreateDirectory(directory);
        foreach (var name in new[] { SidecarEnvironment.PortVariable, SidecarEnvironment.DevToolsPortVariable, SidecarEnvironment.LauncherPathVariable, SidecarEnvironment.DatabasePathVariable })
        {
            saved[name] = Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    public void Dispose()
    {
        foreach (var (name, value) in saved)
            Environment.SetEnvironmentVariable(name, value);
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public void DefaultsApplyWhenNothingIsSet()
    {
        var env = SidecarEnvironment.Load(Path.Combine(directory, "missing.env"));
        Assert.Equal(SidecarEnvironment.DefaultPort, env.Port);
        Assert.Null(env.LauncherPath);
        Assert.Null(env.DatabasePath);
    }

    [Fact]
    public void EnvFileIsReadAndOsVariablesWin()
    {
        var file = Path.Combine(directory, "hvtk.env");
        File.WriteAllText(file,
            "# comment\n\nHVTK_PORT=20000\nHVTK_LAUNCHER_PATH=C:/from/file.bat\nHVTK_DB_PATH=C:/from/file.db\n");
        Environment.SetEnvironmentVariable(SidecarEnvironment.PortVariable, "21000");

        var env = SidecarEnvironment.Load(file);
        Assert.Equal(21000, env.Port);
        Assert.Equal("C:/from/file.bat", env.LauncherPath);
        Assert.Equal("C:/from/file.db", env.DatabasePath);
    }

    [Fact]
    public void DevToolsPortDefaultsAndResolvesFromFileAndEnvironment()
    {
        var missing = SidecarEnvironment.Load(Path.Combine(directory, "missing.env"));
        Assert.Equal(SidecarEnvironment.DefaultDevToolsPort, missing.DevToolsPort);

        var file = Path.Combine(directory, "hvtk.env");
        File.WriteAllText(file, "HVTK_DEVTOOLS_PORT=19000\n");
        Assert.Equal(19000, SidecarEnvironment.Load(file).DevToolsPort);

        Environment.SetEnvironmentVariable(SidecarEnvironment.DevToolsPortVariable, "19001");
        Assert.Equal(19001, SidecarEnvironment.Load(file).DevToolsPort);

        Environment.SetEnvironmentVariable(SidecarEnvironment.DevToolsPortVariable, "99999");
        Assert.Equal(SidecarEnvironment.DefaultDevToolsPort, SidecarEnvironment.Load(file).DevToolsPort);
    }

    [Fact]
    public void InvalidPortFallsBackToDefault()
    {
        var file = Path.Combine(directory, "hvtk.env");
        File.WriteAllText(file, "HVTK_PORT=not-a-number\n");
        Assert.Equal(SidecarEnvironment.DefaultPort, SidecarEnvironment.Load(file).Port);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("65536")]
    [InlineData("99999")]
    public void OutOfRangePortFallsBackToDefault(string port)
    {
        var file = Path.Combine(directory, "hvtk.env");
        File.WriteAllText(file, $"HVTK_PORT={port}\n");
        Assert.Equal(SidecarEnvironment.DefaultPort, SidecarEnvironment.Load(file).Port);
    }

    [Fact]
    public void ParseStripsMatchingOuterQuotes()
    {
        var values = SidecarEnvironment.Parse("HVTK_DB_PATH=\"C:\\My Folder\\memory.db\"\nHVTK_LAUNCHER_PATH='C:\\my server.bat'\nHVTK_PORT=18420\n");
        Assert.Equal(@"C:\My Folder\memory.db", values[SidecarEnvironment.DatabasePathVariable]);
        Assert.Equal(@"C:\my server.bat", values[SidecarEnvironment.LauncherPathVariable]);
        Assert.Equal("18420", values[SidecarEnvironment.PortVariable]);
    }

    [Fact]
    public void ParseIgnoresCommentsBlanksAndMalformedLines()
    {
        var values = SidecarEnvironment.Parse("# c\n\n  \nNOSEPARATOR\n HVTK_PORT = 22000 \n=orphan\nKEY=a=b\n");
        Assert.Equal("22000", values[SidecarEnvironment.PortVariable]);
        Assert.Equal("a=b", values["KEY"]);
        Assert.Equal(2, values.Count);
    }
}
