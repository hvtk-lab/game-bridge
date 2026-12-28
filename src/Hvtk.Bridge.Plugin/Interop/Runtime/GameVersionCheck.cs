using System.Security.Cryptography;

namespace Hvtk.Bridge.Game.Interop.Runtime;

internal enum GameVersionMatchSource
{
    None,
    InteropHash,
    GameAssemblySha256,
}

internal sealed record GameVersionCheckResult(
    bool IsSupported,
    GameVersionMatchSource Source,
    string? InteropHash,
    string? GameAssemblySha256);

internal static class GameVersionCheck
{
    internal const string SupportedInteropHash = "862f9bcd62ae301e035e7df8e2a14935";
    internal const string SupportedGameAssemblySha256 = "64afc297d98ad6b8d8c1909a529395e921b6f9ac4d94c23eaedd04b7ad1b64d8";

    public static GameVersionCheckResult Evaluate(string bepInExRootPath, string gameRootPath) =>
        Evaluate(bepInExRootPath, gameRootPath, SupportedInteropHash, SupportedGameAssemblySha256);

    internal static GameVersionCheckResult Evaluate(
        string bepInExRootPath,
        string gameRootPath,
        string expectedInteropHash,
        string expectedGameAssemblySha256)
    {
        var interopHash = string.IsNullOrWhiteSpace(bepInExRootPath)
            ? null
            : TryReadTrimmed(Path.Combine(bepInExRootPath, "interop", "assembly-hash.txt"));
        if (string.Equals(interopHash, expectedInteropHash, StringComparison.OrdinalIgnoreCase))
            return new GameVersionCheckResult(true, GameVersionMatchSource.InteropHash, interopHash, null);

        var gameAssemblySha256 = string.IsNullOrWhiteSpace(gameRootPath)
            ? null
            : TryComputeSha256(Path.Combine(gameRootPath, "GameAssembly.dll"));
        if (string.Equals(gameAssemblySha256, expectedGameAssemblySha256, StringComparison.OrdinalIgnoreCase))
            return new GameVersionCheckResult(true, GameVersionMatchSource.GameAssemblySha256, interopHash, gameAssemblySha256);

        return new GameVersionCheckResult(false, GameVersionMatchSource.None, interopHash, gameAssemblySha256);
    }

    private static string? TryReadTrimmed(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            var value = File.ReadAllText(path).Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? TryComputeSha256(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
