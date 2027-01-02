using System.Text.Json;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Capture;

public sealed class HeroLifecycleClassifierTests
{
    [Fact]
    public void L04_PrefersPositiveNativeBirthYearThenMetadataAndAppliesStrictGreaterThanGameYear()
    {
        var warnings = new List<string>();
        var roster = new[]
        {
            "WJ1005215", // Cao Kai: native 205 > 200 -> pre-birth
            "WJ1000115", // Cao Fang: native missing, metadata 232 > 200 -> pre-birth
            "WJ1014415", // Cao Huan: native 246 > 200, metadata 240 (conflict warning, native wins) -> pre-birth
            "WJ10136",   // Cao Ang: native 175 <= 200 -> deceased
            "WJ20001",   // Born exact gameYear 200 (200 > 200 is false) -> deceased
            "WJ20002",   // Both birth years missing/invalid (0 / -5) -> deceased (legacy fallback)
            "WJ10001",   // Active hero also marked dead -> excluded from both sets
        };
        var dead = new HashSet<string>(roster, StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal) { "WJ10001" };
        var nativeBirth = new Dictionary<string, int?>(StringComparer.Ordinal)
        {
            ["WJ1005215"] = 205,
            ["WJ1000115"] = null,
            ["WJ1014415"] = 246,
            ["WJ10136"] = 175,
            ["WJ20001"] = 200,
            ["WJ20002"] = 0,
        };
        var metaBirth = new Dictionary<string, int?>(StringComparer.Ordinal)
        {
            ["WJ1005215"] = 205,
            ["WJ1000115"] = 232,
            ["WJ1014415"] = 240,
            ["WJ10136"] = 175,
            ["WJ20001"] = 200,
            ["WJ20002"] = -5,
        };

        var result = HeroLifecycleClassifier.Classify(
            gameYear: 200,
            readRosterIds: () => roster,
            isDead: dead.Contains,
            readNativeBirthYear: id => nativeBirth.GetValueOrDefault(id),
            readMetadataBirthYear: id => metaBirth.GetValueOrDefault(id),
            activeHeroIds: active,
            warn: warnings.Add);

        Assert.NotNull(result);
        Assert.Equal(new[] { "WJ1000115", "WJ1005215", "WJ1014415" }, result!.PreBirthDeathHeroIds);
        Assert.Equal(new[] { "WJ10136", "WJ20001", "WJ20002" }, result.DeceasedHeroIds);
        Assert.Empty(result.PreBirthDeathHeroIds.Intersect(result.DeceasedHeroIds, StringComparer.Ordinal));
        Assert.DoesNotContain("WJ10001", result.DeceasedHeroIds);
        Assert.DoesNotContain("WJ10001", result.PreBirthDeathHeroIds);
        Assert.Contains(warnings, w => w.Contains("WJ1014415") && w.Contains("246") && w.Contains("240"));
    }

    [Fact]
    public void UnavailableRosterReturnsNullInsteadOfFabricatingEmptyCoverage()
    {
        var nullResult = HeroLifecycleClassifier.Classify(
            200,
            () => null,
            _ => true,
            _ => 205,
            _ => 205);
        Assert.Null(nullResult);

        var warnings = new List<string>();
        var throwingResult = HeroLifecycleClassifier.Classify(
            200,
            () => throw new InvalidOperationException("roster unreadable"),
            _ => true,
            _ => 205,
            _ => 205,
            warn: warnings.Add);
        Assert.Null(throwingResult);
        Assert.Single(warnings);
    }

    [Fact]
    public void DayTickPreBirthDeathHeroIdsWireSerializationMatchesContract()
    {
        var populated = new DayTick(
            new GameDate(200, 6, 14),
            Array.Empty<HeroSnapshot>(),
            DeceasedHeroIds: new[] { "WJ10136" },
            PreBirthDeathHeroIds: new[] { "WJ1005215", "WJ1000115" });
        var json = JsonSerializer.Serialize<BridgeEvent>(populated, WireJson.Options);
        Assert.Contains("\"preBirthDeathHeroIds\":[\"WJ1005215\",\"WJ1000115\"]", json);
        var decoded = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(json, WireJson.Options));
        Assert.Equal(new[] { "WJ1005215", "WJ1000115" }, decoded.PreBirthDeathHeroIds);

        var confirmedEmpty = new DayTick(
            new GameDate(200, 6, 14),
            Array.Empty<HeroSnapshot>(),
            DeceasedHeroIds: Array.Empty<string>(),
            PreBirthDeathHeroIds: Array.Empty<string>());
        var emptyJson = JsonSerializer.Serialize<BridgeEvent>(confirmedEmpty, WireJson.Options);
        Assert.Contains("\"preBirthDeathHeroIds\":[]", emptyJson);

        var unavailable = new DayTick(new GameDate(200, 6, 14), Array.Empty<HeroSnapshot>());
        var unavailableJson = JsonSerializer.Serialize<BridgeEvent>(unavailable, WireJson.Options);
        Assert.DoesNotContain("preBirthDeathHeroIds", unavailableJson);
    }

    [Fact]
    public void L11_PreBirthSuppressedTargetStillFailsRepairIdentityFenceWithZeroWrites()
    {
        var snap = HeroIdentityNormalizer.ComputeRepairSnapshotToken("sess-1", new NativeHeroIdentitySnapshot(new Dictionary<string, string>()));
        var cmd = new RevokeRelation("cmd-1", new HeroPair("WJ10001", "WJ1005215"), BondType.SWORN_BOND, RepairSnapshotId: snap);
        var liveActive = new HashSet<string>(StringComparer.Ordinal) { "WJ10001" };
        // WJ1005215 was excluded from deceasedHeroIds by F2a classifier, and is also NOT active.
        var liveDeceased = new HashSet<string>(StringComparer.Ordinal);

        var fence = BondRepairVerifier.CheckIdentityFence(
            cmd,
            snap,
            new NativeHeroIdentitySnapshot(new Dictionary<string, string>()),
            liveActive,
            liveDeceased);

        Assert.NotNull(fence);
        Assert.Equal(BondRepairStatus.SUPERSEDED, fence!.Status);
        Assert.Equal("target_not_active", fence.Reason);
    }
}
