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
    public void MarksRomanceUnavailableWhenSpouseListFailsAndPlacesUnclassifiedPartnersSeparately()
    {
        var sworn = new HashSet<string>(StringComparer.Ordinal) { "b" };
        var romantic = new HashSet<string>(StringComparer.Ordinal) { "c", "d" };

        // Auxiliary spouse list unavailable -> romance cannot distinguish spouse vs unmarried romance.
        var noSpouse = NativeBondReader.Build("a", sworn, romantic, spouseIds: null, AlwaysBeloved);
        Assert.NotNull(noSpouse);
        Assert.Equal(new[] { "b" }, noSpouse!.Sworn);
        Assert.Null(noSpouse.Romance);
        Assert.Null(noSpouse.UnclassifiedRomance);
        Assert.Null(noSpouse.Spouse);

        // D22: stage classification fails -> partner moves to UnclassifiedRomance without guessing LOVER
        // or discarding other classified partners or sworn/spouse slots.
        var mixed = NativeBondReader.Build(
            "a", sworn, romantic, new HashSet<string>(),
            id => id == "c" ? BondType.BELOVED : null);
        Assert.NotNull(mixed);
        Assert.Equal(new[] { "b" }, mixed!.Sworn);
        Assert.Empty(mixed.Spouse!);
        Assert.Equal(BondType.BELOVED, Assert.Single(mixed.Romance!).Value);
        Assert.Equal("c", mixed.Romance!.Keys.Single());
        Assert.Equal(new[] { "d" }, mixed.UnclassifiedRomance);

        // Returning SPOUSE or SWORN_BOND from classifier is rejected into UnclassifiedRomance (never guessed).
        var invalidClass = NativeBondReader.Build(
            "a", sworn, new HashSet<string> { "c" }, new HashSet<string>(),
            _ => BondType.SPOUSE);
        Assert.Empty(invalidClass!.Romance!);
        Assert.Equal(new[] { "c" }, invalidClass.UnclassifiedRomance);
    }

    [Fact]
    public void ClassifyUnmarriedStageFollowsD22()
    {
        Assert.Null(NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: true, NativeRelationStage.Known(RelationStage.LOVER)));
        Assert.Null(NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: true, NativeRelationStage.Known(RelationStage.GIRLFRIEND)));
        Assert.Equal(BondType.BELOVED, NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: false, NativeRelationStage.Known(RelationStage.GIRLFRIEND)));
        Assert.Equal(BondType.LOVER, NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: false, NativeRelationStage.Known(RelationStage.LOVER)));
        Assert.Null(NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: false, NativeRelationStage.Unknown(99)));
        Assert.Null(NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: false, NativeRelationStage.Known(RelationStage.FRIEND)));
        Assert.Null(NativeBondReader.ClassifyUnmarriedStage(isNpcToNpc: false, observedStage: null));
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
