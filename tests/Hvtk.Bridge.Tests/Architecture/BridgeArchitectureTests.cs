using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;
using static Hvtk.Bridge.Tests.Architecture.ProjectDependencyTests;

namespace Hvtk.Bridge.Tests.Architecture;

public class BridgeArchitectureTests
{
    private const string Wire = "Hvtk.Bridge.Wire";
    private const string Sync = "Hvtk.Bridge.Sync";
    private const string Sidecar = "Hvtk.Bridge.Sidecar";
    private const string Game = "Hvtk.Bridge.Game";
    private const string Capture = Game + ".Capture";
    private const string Commands = Game + ".Commands";
    private const string Lifecycle = Game + ".Lifecycle";
    private const string Interop = Game + ".Interop";
    private const string InteropBonds = Interop + ".Bonds";
    private const string InteropWorld = Interop + ".World";
    private const string InteropRuntime = Interop + ".Runtime";

    // Keys also define the complete set of production folders.
    private static readonly Dictionary<string, string[]> Dependencies = new()
    {
        [Wire] = [],
        [Sidecar] = [Wire],
        [Sync] = [Wire, Sidecar],
        [Game] = [Capture, InteropWorld, Lifecycle, Sidecar, Sync, Wire],
        [Lifecycle] = [Capture, Commands, InteropBonds, InteropRuntime, InteropWorld, Sync, Wire],
        [Capture] = [InteropRuntime, InteropWorld, Wire],
        [Commands] = [InteropBonds, InteropWorld, Wire],
        [InteropBonds] = [Wire, InteropRuntime, InteropWorld],
        [InteropWorld] = [Wire, InteropBonds, InteropRuntime],
        [InteropRuntime] = [Wire],
        [Host] = [Sidecar],
        [Ui + ".Formatting"] = [Wire],
        [Ui + ".Config"] = [Wire, Ui + ".Localization"],
        [Ui + ".Localization"] = [Wire, Ui + ".Formatting", Lifecycle + ".SocialSession"],
        [Ui + ".Windows"] = [Wire, Sync + ".BridgeConnectionState", Ui + ".Formatting", Ui + ".Localization", Lifecycle + ".SocialSession"],
        [Ui] = [Wire, Ui + ".Config", Ui + ".Windows", Ui + ".Localization", Game + ".Plugin", Host + ".Plugin", Lifecycle + ".SocialSession", Sync + ".BridgeConnectionState"],
    };

    private static readonly Dictionary<string, string> Roles = new()
    {
        ["Coordinator"] = Lifecycle, ["Capturer"] = Capture, ["Executor"] = Commands,
        ["Renderer"] = Commands, ["Interop"] = Interop,
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AllProductionSourcesRespectTheirBoundaries(bool debug)
    {
        var options = new CSharpParseOptions(LanguageVersion.CSharp10,
            preprocessorSymbols: debug ? ["NET6_0", "DEBUG", "TRACE"] : ["NET6_0", "TRACE"]);
        var scanned = new List<string>();
        var errors = new List<string>();
        foreach (var project in Projects)
        {
            var dir = Path.Combine(SourceRoot, project);
            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories).Where(f => !IsBuildOutput(f)).ToArray();
            Assert.NotEmpty(files);
            foreach (var file in files)
            {
                var prefix = project switch { Core => "Hvtk.Bridge", Plugin => Game, _ => project };
                var folder = Path.GetDirectoryName(Path.GetRelativePath(dir, file))!;
                var layer = folder.Length == 0 ? prefix : prefix + "." + folder.Replace(Path.DirectorySeparatorChar, '.');
                Assert.Contains(layer, Dependencies.Keys);
                if (project == Core)
                    Assert.True(layer is Wire or Sync or Sidecar, $"Unexpected Core layer in {file}");
                var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, file);
                errors.AddRange(Violations(tree, layer));
                scanned.Add(tree.FilePath);
            }
        }
        var disk = Directory.GetFiles(SourceRoot, "*.cs", SearchOption.AllDirectories).Where(f => !IsBuildOutput(f));
        Assert.Equal(disk.Order(), scanned.Order());
        Assert.Empty(errors);
    }

    private static IEnumerable<string> Violations(SyntaxTree tree, string layer)
    {
        var root = tree.GetCompilationUnitRoot();
        string Error(SyntaxToken token, string message) =>
            $"{tree.FilePath}:{token.GetLocation().GetLineSpan().StartLinePosition.Line + 1} {layer}: {message}";

        foreach (var diagnostic in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
            yield return diagnostic.ToString();

        var spaces = root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().ToArray();
        if (spaces.Length != 1 || spaces[0].Name.ToString() != layer)
            yield return Error(root.GetFirstToken(), "Namespace must match the project and folder.");

        foreach (var type in root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
            foreach (var (suffix, owner) in Roles)
                if (type.Identifier.ValueText.EndsWith(suffix, StringComparison.Ordinal) &&
                    (owner == Interop ? !Under(layer, Interop) : layer != owner))
                    yield return Error(type.Identifier, $"{type.Identifier.ValueText} belongs in {owner}.");

        foreach (var token in root.DescendantTokens().Where(t => t.IsKind(SyntaxKind.IdentifierToken)))
        {
            var id = token.ValueText;
            if (!Under(layer, Interop) && id.Length == 11 && id.All(c => c is >= 'A' and <= 'Z'))
                yield return Error(token, $"Native identifier {id} belongs in Interop.");
            if (layer is Wire or Sync or Sidecar &&
                (id is "UnityEngine" or "BepInEx" or "HarmonyLib" or "TKUIKit" || id.StartsWith("Il2Cpp", StringComparison.Ordinal)))
                yield return Error(token, $"Core cannot reference {id}.");
        }

        // Inspect both type names and expression chains (e.g. global::X.Y.Method()).
        foreach (var node in root.DescendantNodes().Where(n =>
                     n is IdentifierNameSyntax { Parent: UsingDirectiveSyntax } or QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberAccessExpressionSyntax))
        {
            if (node.Parent is BaseNamespaceDeclarationSyntax ||
                node.Parent is QualifiedNameSyntax ||
                node.Parent is MemberAccessExpressionSyntax access && access.Expression == node)
                continue;
            var path = string.Concat(node.DescendantTokens().TakeWhile(t =>
                t.IsKind(SyntaxKind.IdentifierToken) || t.IsKind(SyntaxKind.GlobalKeyword) ||
                t.IsKind(SyntaxKind.DotToken) || t.IsKind(SyntaxKind.ColonColonToken))
                .Select(t => t.ValueText)).Replace("global::", "");
            var target = Expand(path, layer);
            if (target == null)
                continue;

            // Global imports bypass per-file checks. Do not allow aliases to broad parent namespaces either.
            var import = node.FirstAncestorOrSelf<UsingDirectiveSyntax>();
            var owner = Dependencies.Keys.Where(key => Under(target, key)).MaxBy(key => key.Length);
            var allowed = owner == layer || Dependencies[layer].Any(key =>
                key == owner || (owner != null && Under(key, owner) && Under(target, key)));
            if (!allowed || import?.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) == true)
                yield return Error(node.GetFirstToken(), $"Disallowed dependency on {target}.");
        }
    }

    private static bool Under(string name, string prefix) =>
        name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal);

    private static string? Expand(string path, string layer)
    {
        if (Under(path, "Hvtk"))
            return path;
        if (Under(layer, Game) && path.Split('.')[0] is "Capture" or "Commands" or "Lifecycle" or "Interop")
            return Game + "." + path;
        if (Under(layer, "Hvtk.Bridge") && path.Split('.')[0] is "Game" or "Wire" or "Sync" or "Sidecar")
            return "Hvtk.Bridge." + path;
        return null;
    }

    [Theory]
    [InlineData(Capture, "using Hvtk.Bridge.Game.Interop.World;", "class SnapshotCapturer {}", true)]
    [InlineData(Capture, "using Hvtk.Bridge.Game.Interop.Bonds;", "class SnapshotCapturer {}", false)]
    [InlineData(Ui, "using Session = Hvtk.Bridge.Game.Lifecycle.SocialSession;", "", true)]
    [InlineData(Ui, "using Hvtk.Bridge.Game.Lifecycle;", "", false)]
    [InlineData(InteropWorld, "using Hvtk.Bridge.Game.Capture;", "", false)]
    [InlineData(Capture, "using Hvtk.Bridge.Game.Commands;", "", false)]
    [InlineData(Commands, "using Short = Capture;", "", false)]
    [InlineData(Wire, "global using Hvtk.Bridge.Wire;", "", false)]
    [InlineData(Commands, "using Bad = global::Hvtk.Bridge.Game.Capture.SnapshotCapturer;", "", false)]
    [InlineData(InteropRuntime, "using static Hvtk.Bridge.Sync.BridgeConnection;", "", false)]
    [InlineData(Capture, "", "class A { void M() => global::Hvtk.Bridge.Game.Commands.Bad.Apply(); }", false)]
    [InlineData(Commands, "", "class A { Capture.SnapshotCapturer c; }", false)]
    [InlineData(Host, "using Hvtk.Bridge.Game.Lifecycle;", "", false)]
    [InlineData(Ui, "using Hvtk.Bridge.Game.Interop;", "", false)]
    [InlineData(Wire, "using UnityEngine;", "", false)]
    [InlineData(Sidecar, "using Hvtk.Bridge.Sync;", "", false)]
    [InlineData(Capture, "", "class WrongExecutor {}", false)]
    [InlineData(InteropBonds, "", "class ABCDEFGHIJK {}", true)]
    [InlineData(Ui, "", "class ABCDEFGHIJK {}", false)]
    [InlineData(Capture, "", "class A { string s = \"Hvtk.Bridge.Game.Commands\"; } // ABCDEFGHIJK", true)]
    public void RulesRecognizeExamples(string layer, string imports, string body, bool valid)
    {
        var tree = CSharpSyntaxTree.ParseText($"{imports} namespace {layer}; {body}");
        Assert.Empty(tree.GetDiagnostics());
        var errors = Violations(tree, layer);
        if (valid) Assert.Empty(errors);
        else Assert.NotEmpty(errors);
    }
}
