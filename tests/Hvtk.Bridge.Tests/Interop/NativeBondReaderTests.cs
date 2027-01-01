using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class NativeBondReaderTests
{
    private static readonly Func<string, BondType?> AlwaysBeloved = _ => BondType.BELOVED;

    [Fact]
    public void KeepsIndependentSlotsWhenOneSourceFails()
    {
        var sworn = new HashSet<string>(StringComparer.Ordinal) { "b" };
        var spouse = new HashSet<string>(StringComparer.Ordinal) { "c" };

        var snap = NativeBondReader.Build("a", sworn, romanticIds: null, spouse, AlwaysBeloved);
        Assert.NotNull(snap);
        Assert.Equal(new[] { "b" }, snap!.Sworn);
        Assert.Null(snap.Romance);
        Assert.Equal(new[] { "c" }, snap.Spouse);

        var swornMissing = NativeBondReader.Build("a", swornIds: null, new HashSet<string> { "c", "d" }, spouse, AlwaysBeloved);
        Assert.NotNull(swornMissing);
        Assert.Null(swornMissing!.Sworn);
        Assert.Equal(new[] { "c" }, swornMissing.Spouse);
        Assert.Equal(BondType.BELOVED, swornMissing.Romance!["d"]);
        Assert.DoesNotContain("c", swornMissing.Romance.Keys);
    }

    [Fact]
    public void MarksRomanceUnavailableWhenSpouseListOrStageReadFails()
    {
        var sworn = new HashSet<string>(StringComparer.Ordinal) { "b" };
        var romantic = new HashSet<string>(StringComparer.Ordinal) { "c" };

        // Auxiliary spouse list unavailable -> romance cannot distinguish spouse vs unmarried romance.
        var noSpouse = NativeBondReader.Build("a", sworn, romantic, spouseIds: null, AlwaysBeloved);
        Assert.NotNull(noSpouse);
        Assert.Equal(new[] { "b" }, noSpouse!.Sworn);
        Assert.Null(noSpouse.Romance);
        Assert.Null(noSpouse.Spouse);

        // Auxiliary stage classification fails -> romance becomes unavailable without guessing.
        var stageFailed = NativeBondReader.Build("a", sworn, romantic, new HashSet<string>(), _ => null);
        Assert.NotNull(stageFailed);
        Assert.Equal(new[] { "b" }, stageFailed!.Sworn);
        Assert.Null(stageFailed.Romance);
        Assert.Empty(stageFailed.Spouse!);

        // Returning SPOUSE or SWORN_BOND from classifier is also rejected safely.
        var invalidClass = NativeBondReader.Build("a", sworn, romantic, new HashSet<string>(), _ => BondType.SPOUSE);
        Assert.Null(invalidClass!.Romance);
    }

    [Fact]
    public void ReturnsNullWhenAllSourcesFailAndEmptyCollectionsWhenConfirmedEmpty()
    {
        Assert.Null(NativeBondReader.Build("a", null, null, null, AlwaysBeloved));

        var empty = NativeBondReader.Build("a", new HashSet<string>(), new HashSet<string>(), new HashSet<string>(), AlwaysBeloved);
        Assert.NotNull(empty);
        Assert.Empty(empty!.Sworn!);
        Assert.Empty(empty.Romance!);
        Assert.Empty(empty.Spouse!);
    }

    [Fact]
    public void StripsSelfReferencesAndDeduplicatesSpouseFromRomance()
    {
        var snap = NativeBondReader.Build(
            "a",
            new HashSet<string> { "a", "b", " " },
            new HashSet<string> { "a", "c", "d" },
            new HashSet<string> { "a", "c" },
            id => id == "d" ? BondType.LOVER : BondType.BELOVED);

        Assert.NotNull(snap);
        Assert.Equal(new[] { "b" }, snap!.Sworn);
        Assert.Equal(new[] { "c" }, snap.Spouse);
        Assert.Equal(BondType.LOVER, Assert.Single(snap.Romance!).Value);
        Assert.Equal("d", snap.Romance!.Keys.Single());
    }
}
