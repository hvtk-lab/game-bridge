using System.Xml.Linq;
using Xunit;

namespace Hvtk.Bridge.Tests.Architecture;

public class ProjectDependencyTests
{
    internal const string Core = "Hvtk.Bridge.Core";
    internal const string Plugin = "Hvtk.Bridge.Plugin";
    internal const string Host = "Hvtk.Sidecar.Host";
    internal const string Ui = "Hvtk.Social.UI";

    internal static readonly string[] Projects = [Core, Plugin, Host, Ui];

    internal static string SourceRoot
    {
        get
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "tests", "Hvtk.Bridge.Tests", "Hvtk.Bridge.Tests.csproj")))
                    return Path.Combine(dir.FullName, "src");
            throw new DirectoryNotFoundException("Cannot locate the game-bridge checkout.");
        }
    }

    [Fact]
    public void ProductionProjectsHaveOnlyApprovedReferences()
    {
        string ProjectPath(string name) => Path.Combine(SourceRoot, name, name + ".csproj");
        Assert.Equal(Projects.Select(ProjectPath).Order(), Directory.GetFiles(SourceRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path)).Order());

        foreach (var project in Projects)
        {
            var path = ProjectPath(project);
            var xml = XDocument.Load(path);
            string[] expected = project switch
            {
                Ui => [ProjectPath(Plugin), ProjectPath(Host)],
                Plugin or Host => [ProjectPath(Core)],
                _ => [],
            };
            var references = xml.Descendants("ProjectReference").Select(item =>
                Path.GetFullPath(item.Attribute("Include")!.Value.Replace('\\', '/'), Path.GetDirectoryName(path)!));
            Assert.Equal(expected, references);

            foreach (var item in xml.Descendants().Where(e => e.Name.LocalName is "Reference" or "PackageReference"))
            {
                var name = $"{item.Attribute("Include")} {item.Attribute("Update")} {item.Element("HintPath")}";
                Assert.DoesNotContain("Microsoft.CodeAnalysis", name, StringComparison.OrdinalIgnoreCase);
                if (project != Plugin)
                    Assert.DoesNotContain("Assembly-CSharp", name, StringComparison.OrdinalIgnoreCase);
                if (project == Core)
                    Assert.DoesNotMatch("(?i)UnityEngine|BepInEx|Harmony|Il2Cpp|TKUIKit|GameRoot", name);
            }
        }
    }

    [Fact]
    public void OnlyOneProductionProjectDeclaresBepInPlugin()
    {
        var pluginFiles = Directory.GetFiles(SourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path))
            .Where(path => File.ReadAllText(path).Contains("[BepInPlugin(", StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(SourceRoot, path).Replace('\\', '/'))
            .Order()
            .ToArray();

        Assert.Equal([$"Hvtk.Social.UI/Plugin.cs"], pluginFiles);
    }

    internal static bool IsBuildOutput(string path) =>
        Path.GetRelativePath(SourceRoot, path).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj");
}
