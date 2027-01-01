using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class ScenarioProfileCaptureTests
{
    private static GameMetadata VanillaMetadata(bool completeClans = true)
    {
        var meta = new GameMetadata
        {
            HeroCatalogueSha256 = ScenarioProfileCapture.ExpectedHeroSha256,
            StoryHeroCatalogueSha256 = ScenarioProfileCapture.ExpectedStoryHeroSha256,
            GentryCatalogueSha256 = ScenarioProfileCapture.ExpectedGentrySha256,
            ScenarioClansComplete = completeClans,
        };
        if (completeClans)
        {
            meta.ScenarioClans["GI100715"] = new NativeClanSnapshot(
                HeadHeroId: null,
                MemberHeroIds: new[] { "WJ10819", "WJ10001", "WJ10816", "WJ10036", "WJ10137" });
        }
        return meta;
    }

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

        // Incomplete clan metadata must not fabricate fallback anchors.
        var incomplete = ScenarioProfileCapture.Capture(
            VanillaMetadata(completeClans: false),
            _ => new NativeFamilySnapshot(Fathers: Array.Empty<string>()));
        Assert.Null(incomplete!.AnchorFamilies);
    }

    [Fact]
    public void SkipsAlreadyCapturedLiveHeroesAndIsolatesPerHeroReadFailures()
    {
        var metadata = VanillaMetadata();
        metadata.ScenarioClans["GI103215"] = new NativeClanSnapshot(
            HeadHeroId: null,
            MemberHeroIds: new[] { "WJ10034", "WJ10035", "WJ99999" });

        var readIds = new List<string>();
        var warnings = new List<string>();
        var alreadyCaptured = new HashSet<string>(StringComparer.Ordinal) { "WJ10001", "WJ10034" };

        var snap = ScenarioProfileCapture.Capture(
            metadata,
            id =>
            {
                readIds.Add(id);
                if (id == "WJ99999")
                    throw new InvalidOperationException("simulated native lookup failure");
                return new NativeFamilySnapshot(Fathers: Array.Empty<string>());
            },
            alreadyCaptured,
            warnings.Add);

        Assert.DoesNotContain("WJ10001", readIds);
        Assert.DoesNotContain("WJ10034", readIds);
        Assert.Contains("WJ10816", readIds);
        Assert.Contains("WJ10035", readIds);
        Assert.Single(warnings);
        Assert.Contains("WJ99999", warnings[0]);
        Assert.NotNull(snap!.AnchorFamilies);
        Assert.True(snap.AnchorFamilies!.ContainsKey("WJ10035"));
        Assert.False(snap.AnchorFamilies.ContainsKey("WJ99999"));
    }
}
