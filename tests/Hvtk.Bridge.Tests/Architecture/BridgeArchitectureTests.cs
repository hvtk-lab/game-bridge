using System.Text.RegularExpressions;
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
    private const string DevTools = Game + ".DevTools";
    private const string Interop = Game + ".Interop";
    private const string InteropBonds = Interop + ".Bonds";
    private const string InteropWorld = Interop + ".World";
    private const string InteropRuntime = Interop + ".Runtime";

    private static readonly Regex NativeSymbol = new(@"\b[A-Z]{11}\b", RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> NativeBindingTypes = new(StringComparer.Ordinal)
    {
        ["Interop/Bonds/NativeBondEntryBindings.cs"] = InteropBonds + ".NativeBondEntryBindings",
        ["Interop/Bonds/NativeBondEventBindings.cs"] = InteropBonds + ".NativeBondEventBindings",
        ["Interop/Bonds/NativeConversationBindings.cs"] = InteropBonds + ".NativeConversationBindings",
        ["Interop/World/NativeBattleBindings.cs"] = InteropWorld + ".NativeBattleBindings",
        ["Interop/World/NativeHeroBindings.cs"] = InteropWorld + ".NativeHeroBindings",
        ["Interop/World/NativeOrganizationBindings.cs"] = InteropWorld + ".NativeOrganizationBindings",
        ["Interop/World/NativeSaveBindings.cs"] = InteropWorld + ".NativeSaveBindings",
        ["Interop/World/NativeVersionHookBindings.cs"] = InteropWorld + ".NativeVersionHookBindings",
        ["Interop/World/NativeWorldBindings.cs"] = InteropWorld + ".NativeWorldBindings",
    };

    // Keys also define the complete set of production folders.
    private static readonly Dictionary<string, string[]> Dependencies = new()
    {
        [Wire] = [],
        [Sidecar] = [Wire],
        [Sync] = [Wire, Sidecar],
        [Game] = [Capture, DevTools, InteropWorld, Lifecycle, Sidecar, Sync, Wire],
        [Lifecycle] = [Capture, Commands, InteropBonds, InteropRuntime, InteropWorld, Sync, Wire],
        [DevTools] = [Sync, Wire],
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
            preprocessorSymbols: debug ? ["NET6_0", "DEBUG", "TRACE", "HVTK_DEVTOOLS"] : ["NET6_0", "TRACE", "HVTK_DEVTOOLS"]);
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
                errors.AddRange(Violations(tree, layer, Path.GetRelativePath(dir, file).Replace('\\', '/')));
                scanned.Add(tree.FilePath);
            }
        }
        var disk = Directory.GetFiles(SourceRoot, "*.cs", SearchOption.AllDirectories).Where(f => !IsBuildOutput(f));
        Assert.Equal(disk.Order(), scanned.Order());
        Assert.Empty(errors);
    }

    private static IEnumerable<string> Violations(SyntaxTree tree, string layer, string relativePath = "")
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
            if (!Under(layer, Interop) && NativeSymbol.IsMatch(id))
                yield return Error(token, $"Native identifier {id} belongs in Interop.");
            if (layer is Wire or Sync or Sidecar &&
                (id is "UnityEngine" or "BepInEx" or "HarmonyLib" or "TKUIKit" || id.StartsWith("Il2Cpp", StringComparison.Ordinal)))
                yield return Error(token, $"Core cannot reference {id}.");
        }

        if (Under(layer, Interop))
            foreach (var token in root.DescendantTokens())
                if (token.Kind() is SyntaxKind.IdentifierToken or SyntaxKind.StringLiteralToken or SyntaxKind.InterpolatedStringTextToken &&
                    NativeSymbol.Match(token.ValueText) is { Success: true } match &&
                    !IsNativeTypeAlias(token) && !IsRegisteredBinding(token, relativePath))
                    yield return Error(token, $"Native symbol {match.Value} must be in a file-level type alias or registered binding type.");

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

    private static bool IsNativeTypeAlias(SyntaxToken token) =>
        token.IsKind(SyntaxKind.IdentifierToken) &&
        token.Parent?.FirstAncestorOrSelf<UsingDirectiveSyntax>() is
            { Parent: CompilationUnitSyntax, Alias: not null, Name: { } target } directive &&
        !directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) && target.Span.Contains(token.Span);

    private static bool IsRegisteredBinding(SyntaxToken token, string relativePath) =>
        NativeBindingTypes.TryGetValue(relativePath, out var expectedType) &&
        token.Parent?.AncestorsAndSelf().FirstOrDefault(node =>
            node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax) is ClassDeclarationSyntax
        {
            Parent: BaseNamespaceDeclarationSyntax { Parent: CompilationUnitSyntax } space,
            TypeParameterList: null,
        } type &&
        $"{space.Name}.{type.Identifier.ValueText}" == expectedType;

    private static bool Under(string name, string prefix) =>
        name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal);

    private static string? Expand(string path, string layer)
    {
        if (Under(path, "Hvtk"))
            return path;
        if (Under(layer, Game) && path.Split('.')[0] is "Capture" or "Commands" or "Lifecycle" or "DevTools" or "Interop")
            return Game + "." + path;
        if (Under(layer, "Hvtk.Bridge") && path.Split('.')[0] is "Game" or "Wire" or "Sync" or "Sidecar")
            return "Hvtk.Bridge." + path;
        return null;
    }

    [Theory]
    [InlineData("ABCDEFGHIJK M() => default;")]
    [InlineData("void M(ABCDEFGHIJK value) {}")]
    [InlineData("System.Collections.Generic.List<ABCDEFGHIJK> M() => new();")]
    [InlineData("object M(object value) => (ABCDEFGHIJK)value;")]
    [InlineData("object M(NativeHero hero) => hero.ABCDEFGHIJK;")]
    [InlineData("bool M(object value) => value is { ABCDEFGHIJK: 3 };")]
    [InlineData("object M() => typeof(ABCDEFGHIJK);")]
    [InlineData("string M() => nameof(NativeHero.ABCDEFGHIJK);")]
    [InlineData("object M() => typeof(NativeHero).GetMethod(\"Native.ABCDEFGHIJK\");")]
    [InlineData("string M() => \"\\u0041BCDEFGHIJK\";")]
    [InlineData("string M() => $\"native.ABCDEFGHIJK{1}\";")]
    [InlineData("void M() { object Local() => typeof(ABCDEFGHIJK); }")]
    [InlineData("System.Action M() => () => NativeHero.ABCDEFGHIJK();")]
    [InlineData("object Property => typeof(ABCDEFGHIJK);")]
    public void NativeSymbolsRequireBindingsInFeatureCode(string member)
    {
        const string imports = "using NativeHero = ABCDEFGHIJK; ";
        const string path = "Interop/World/NativeHeroBindings.cs";

        Assert.Single(NativeExampleViolations(imports, $"class HeroFeature {{ {member} }}", path));
        Assert.Empty(NativeExampleViolations(imports, $"class NativeHeroBindings {{ {member} }}", path));
    }

    [Theory]
    [InlineData("Interop/World/NativeHeroBindings.cs", "class NativeHeroBindings { object M() => typeof(ABCDEFGHIJK); }", true)]
    [InlineData("Interop/World/Other.cs", "class NativeHeroBindings { object M() => typeof(ABCDEFGHIJK); }", false)]
    [InlineData("Interop/World/NativeHeroBindings.cs", "class Other { class NativeHeroBindings { object M() => typeof(ABCDEFGHIJK); } }", false)]
    [InlineData("Interop/World/NativeHeroBindings.cs", "class NativeHeroBindings { class Nested { object M() => typeof(ABCDEFGHIJK); } }", false)]
    [InlineData("Interop/World/NativeHeroBindings.cs", "class NativeHeroBindings { delegate ABCDEFGHIJK Nested(); }", false)]
    [InlineData("Interop/World/NativeHeroBindings.cs", "class NativeHeroBindings<T> { object M() => typeof(ABCDEFGHIJK); }", false)]
    [InlineData("Interop/World/HeroFeature.cs", "using NativeHero = ABCDEFGHIJK; class HeroFeature {}", false)]
    public void BindingPermissionRequiresExactFileAndType(string path, string body, bool valid)
    {
        Assert.Equal(valid, !NativeExampleViolations("", body, path).Any());
    }

    [Theory]
    [InlineData("using NativeHero = global::ABCDEFGHIJK;", true)]
    [InlineData("using NativeHeroes = System.Collections.Generic.List<ABCDEFGHIJK>;", true)]
    [InlineData("using ABCDEFGHIJK = NativeHero;", false)]
    [InlineData("using static ABCDEFGHIJK;", false)]
    [InlineData("global using NativeHero = ABCDEFGHIJK;", false)]
    public void OnlyFileLevelTypeAliasTargetsMayContainNativeSymbols(string imports, bool valid)
    {
        Assert.Equal(valid, !NativeExampleViolations(imports, "class HeroFeature {}", "Interop/World/HeroFeature.cs").Any());
    }

    [Fact]
    public void ReadableFeatureCodeAllowsAliasesAndIgnoresCommentsAndEventIds()
    {
        const string body = """
            class HeroFeature {
                System.Collections.Generic.List<NativeHero> M(NativeHero value) => new();
                object Cast(object value) => (NativeHero)value;
                bool Matches(NativeHero value) => value is { SpeakerIndex: 0 };
                object Type() => typeof(NativeHero);
                string Name() => nameof(NativeHero.SpeakerIndex);
                object Reflect() => typeof(NativeHero).GetMethod("ResolveSpeaker");
                void LocalFunction() { object Local() => Type(); }
                System.Func<string> Lambda() => () => Name();
                const string EventId = "12345678901"; // ABCDEFGHIJK
            }
            """;
        Assert.Empty(NativeExampleViolations("using NativeHero = ABCDEFGHIJK;", body, "Interop/World/HeroFeature.cs"));
    }

    private static string[] NativeExampleViolations(string imports, string body, string path)
    {
        var tree = CSharpSyntaxTree.ParseText($"{imports} namespace {InteropWorld}; {body}", path: path);
        Assert.Empty(tree.GetDiagnostics());
        return Violations(tree, InteropWorld, path).ToArray();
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
    [InlineData(InteropBonds, "", "class ABCDEFGHIJK {}", false)]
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
