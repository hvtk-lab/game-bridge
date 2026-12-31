using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class ScenarioProfileCaptureTests
{
    private static GameMetadata VanillaMetadata() => new()
    {
        HeroCatalogueSha256 = ScenarioProfileCapture.ExpectedHeroSha256,
        StoryHeroCatalogueSha256 = ScenarioProfileCapture.ExpectedStoryHeroSha256,
        GentryCatalogueSha256 = ScenarioProfileCapture.ExpectedGentrySha256,
    };

    [Fact]
    public void EmitsVanillaProfileIdOnlyWhenAllThreeCatalogueHashesMatch()
    {
        var anchors = new Dictionary<string, NativeFamilySnapshot>(StringComparer.Ordinal)
        {
            ["WJ10816"] = new(Fathers: new[] { "WJ10819" }),
            ["WJ10819"] = new(Fathers: Array.Empty<string>(), Children: new[] { "WJ10001", "WJ10816" }),
        };

        var verified = ScenarioProfileCapture.Capture(VanillaMetadata(), id => anchors.GetValueOrDefault(id));
        Assert.Equal(ScenarioProfileCapture.VanillaProfileId, verified!.ProfileId);
        Assert.Equal(2, verified.AnchorFamilies!.Count);

        var modified = VanillaMetadata();
        modified.HeroCatalogueSha256 = "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff";
        var unverified = ScenarioProfileCapture.Capture(modified, id => anchors.GetValueOrDefault(id));
        Assert.Null(unverified!.ProfileId);
        Assert.Equal(modified.HeroCatalogueSha256, unverified.HeroCatalogueSha256);
    }

    [Fact]
    public void CapturesDeceasedAnchorsIndependentlyAndReturnsNullWithoutMetadata()
    {
        Assert.Null(ScenarioProfileCapture.Capture(null, _ => null));
        var snap = ScenarioProfileCapture.Capture(VanillaMetadata(), _ => null);
        Assert.Equal(ScenarioProfileCapture.VanillaProfileId, snap!.ProfileId);
        Assert.Null(snap.AnchorFamilies);
    }
}
