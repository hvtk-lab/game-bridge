using Xunit;
using static Hvtk.Bridge.Tests.Architecture.ProjectDependencyTests;

namespace Hvtk.Bridge.Tests.Architecture;

public class SwornBondGuardTests
{
    private static string PluginSource(string relativePath) =>
        File.ReadAllText(Path.Combine(SourceRoot, Plugin, relativePath));

    [Fact]
    public void ReloadAndProfileHooksPreserveNativeProgression()
    {
        var save = PluginSource("Interop/Bonds/SwornBondSaveInterop.cs");
        var hooks = save[save.IndexOf("private static void RelationLookup(", StringComparison.Ordinal)..
            save.IndexOf("public static void Reset(", StringComparison.Ordinal)];
        Assert.DoesNotContain("PromoteLevel(", save, StringComparison.Ordinal);
        Assert.DoesNotContain("SetBrotherCategory(", save, StringComparison.Ordinal);
        Assert.DoesNotContain("NormalizeBond(", hooks, StringComparison.Ordinal);
        Assert.DoesNotContain("ClearLevel(", hooks, StringComparison.Ordinal);
        Assert.DoesNotContain("ClearSwornEntries(", hooks, StringComparison.Ordinal);
        Assert.DoesNotContain(".Remove(", hooks, StringComparison.Ordinal);
        Assert.Contains("SweepStaleBonds();", save, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerSwornBondIsBlockedForNativeSpouseOrLover()
    {
        var hero = PluginSource("Interop/World/HeroInterop.cs");
        var world = PluginSource("Interop/World/WorldInterop.cs");

        Assert.Contains("IsNativePlayerLover(string id)", hero, StringComparison.Ordinal);
        Assert.Contains("IsNativePlayerSpouse(npcId)", world, StringComparison.Ordinal);
        Assert.Contains("IsNativePlayerLover(npcId)", world, StringComparison.Ordinal);
        Assert.Contains("Blocked SWORN_SIBLING for", world, StringComparison.Ordinal);
    }

    [Fact]
    public void NpcSwornBondIsBlockedForNativeSpouses()
    {
        var bonds = PluginSource("Interop/Bonds/BondInterop.cs");
        var world = PluginSource("Interop/World/WorldInterop.cs");

        Assert.Contains("AreSpouses(", bonds, StringComparison.Ordinal);
        Assert.Contains("bonds.AreSpouses(first, second)", world, StringComparison.Ordinal);
    }
}
