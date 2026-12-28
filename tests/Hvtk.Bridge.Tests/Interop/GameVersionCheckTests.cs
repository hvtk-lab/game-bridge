using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hvtk.Bridge.Game.Interop.Runtime;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class GameVersionCheckTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), $"hvtk-version-check-{Guid.NewGuid():N}");
    private readonly string bepInExRoot;
    private readonly string gameRoot;

    public GameVersionCheckTests()
    {
        bepInExRoot = Path.Combine(root, "BepInEx");
        gameRoot = root;
        Directory.CreateDirectory(Path.Combine(bepInExRoot, "interop"));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void MatchingInteropHashPassesWithoutReadingGameAssembly()
    {
        File.WriteAllText(Path.Combine(bepInExRoot, "interop", "assembly-hash.txt"), "abc123\r\n");

        var result = GameVersionCheck.Evaluate(bepInExRoot, gameRoot, "abc123", "unused-sha");

        Assert.True(result.IsSupported);
        Assert.Equal(GameVersionMatchSource.InteropHash, result.Source);
        Assert.Equal("abc123", result.InteropHash);
        Assert.Null(result.GameAssemblySha256);
    }

    [Fact]
    public void MismatchedInteropHashFallsBackToGameAssemblySha256()
    {
        File.WriteAllText(Path.Combine(bepInExRoot, "interop", "assembly-hash.txt"), "different-bepinex-hash");
        var expectedSha = WriteFakeGameAssembly("known-1.1.1-binary");

        var result = GameVersionCheck.Evaluate(bepInExRoot, gameRoot, "expected-interop-hash", expectedSha);

        Assert.True(result.IsSupported);
        Assert.Equal(GameVersionMatchSource.GameAssemblySha256, result.Source);
        Assert.Equal("different-bepinex-hash", result.InteropHash);
        Assert.Equal(expectedSha, result.GameAssemblySha256);
    }

    [Fact]
    public void MissingInteropHashFallsBackToGameAssemblySha256()
    {
        var expectedSha = WriteFakeGameAssembly("known-1.1.1-binary");

        var result = GameVersionCheck.Evaluate(bepInExRoot, gameRoot, "expected-interop-hash", expectedSha);

        Assert.True(result.IsSupported);
        Assert.Equal(GameVersionMatchSource.GameAssemblySha256, result.Source);
        Assert.Null(result.InteropHash);
        Assert.Equal(expectedSha, result.GameAssemblySha256);
    }

    [Fact]
    public void MismatchedInteropHashAndGameAssemblyRejectsWithDiagnostics()
    {
        File.WriteAllText(Path.Combine(bepInExRoot, "interop", "assembly-hash.txt"), "other-interop-hash");
        var actualSha = WriteFakeGameAssembly("newer-game-binary");

        var result = GameVersionCheck.Evaluate(bepInExRoot, gameRoot, "expected-interop-hash", "expected-sha256");

        Assert.False(result.IsSupported);
        Assert.Equal(GameVersionMatchSource.None, result.Source);
        Assert.Equal("other-interop-hash", result.InteropHash);
        Assert.Equal(actualSha, result.GameAssemblySha256);
    }

    [Fact]
    public void MissingBothFilesRejectsCleanly()
    {
        var result = GameVersionCheck.Evaluate(bepInExRoot, gameRoot, "expected-interop-hash", "expected-sha256");

        Assert.False(result.IsSupported);
        Assert.Equal(GameVersionMatchSource.None, result.Source);
        Assert.Null(result.InteropHash);
        Assert.Null(result.GameAssemblySha256);
    }

    [Fact]
    public void BlankPathsRejectCleanlyWithoutThrowing()
    {
        var result = GameVersionCheck.Evaluate(" ", "", "expected-interop-hash", "expected-sha256");

        Assert.False(result.IsSupported);
        Assert.Equal(GameVersionMatchSource.None, result.Source);
        Assert.Null(result.InteropHash);
        Assert.Null(result.GameAssemblySha256);
    }

    [Fact]
    public void SupportedHashesMatchReleaseInputsManifest()
    {
        var inputsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "release", "inputs.json"));
        using var doc = JsonDocument.Parse(File.ReadAllText(inputsPath));
        var manifest = doc.RootElement;

        var manifestInteropHash = manifest.GetProperty("gameInteropHash").GetString();
        var manifestGameAssemblySha = manifest.GetProperty("gameInputSha256").GetProperty("GameAssembly.dll").GetString();

        Assert.Equal(GameVersionCheck.SupportedInteropHash, manifestInteropHash);
        Assert.Equal(GameVersionCheck.SupportedGameAssemblySha256, manifestGameAssemblySha);
    }

    private string WriteFakeGameAssembly(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        File.WriteAllBytes(Path.Combine(gameRoot, "GameAssembly.dll"), bytes);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}
