using System.Text.Json;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Capture;

public sealed class HeroIdentityNormalizerTests
{
    [Fact]
    public void I13_CapturesElevenPairsWithStableOrderPreservesWj0AndWj10AndRoundTripsJson()
    {
        var raw = new List<KeyValuePair<string, string>>
        {
            new("WJ10112", "WJ9"),
            new("WJ1029215", "WJ0"),
            new("WJ10199", "WJ10"),
            new("WJ10425", "WJ1"),
            new("WJ10966", "WJ2"),
            new("WJ10644", "WJ3"),
            new("WJ10817", "WJ4"),
            new("WJ10109", "WJ5"),
            new("WJ1015515", "WJ6"),
            new("WJ1014515", "WJ7"),
            new("WJ10968", "WJ8"),
        };

        var warnings = new List<string>();
        var snapshot = HeroIdentityNormalizer.Capture(() => raw, warnings.Add);

        Assert.NotNull(snapshot);
        Assert.Empty(warnings);
        Assert.Equal(11, snapshot!.Replacements.Count);
        Assert.Equal("WJ0", snapshot.Replacements["WJ1029215"]);
        Assert.Equal("WJ9", snapshot.Replacements["WJ10112"]);
        Assert.Equal("WJ10", snapshot.Replacements["WJ10199"]);
        Assert.Equal(raw.Select(x => x.Key).OrderBy(k => k, StringComparer.Ordinal), snapshot.Replacements.Keys);

        var dayTick = new DayTick(new GameDate(200, 6, 14), Array.Empty<HeroSnapshot>(), HeroIdentities: snapshot);
        var json = JsonSerializer.Serialize<BridgeEvent>(dayTick, WireJson.Options);
        var decoded = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(json, WireJson.Options));
        Assert.NotNull(decoded.HeroIdentities);
        Assert.Equal(snapshot.Replacements, decoded.HeroIdentities!.Replacements);
    }

    [Fact]
    public void I13_DistinguishesEmptyUnavailableAndFailureWithoutCoercingErrorToEmpty()
    {
        var empty = HeroIdentityNormalizer.Capture(() => Array.Empty<KeyValuePair<string, string>>());
        Assert.NotNull(empty);
        Assert.Empty(empty!.Replacements);

        var unavailable = HeroIdentityNormalizer.Capture(() => null);
        Assert.Null(unavailable);

        var warnings = new List<string>();
        var failed = HeroIdentityNormalizer.Capture(() => throw new InvalidOperationException("mid-read"), warnings.Add);
        Assert.Null(failed);
        Assert.Single(warnings);

        var dupWarnings = new List<string>();
        var duplicate = HeroIdentityNormalizer.Capture(
            () => new[] { new KeyValuePair<string, string>("WJ10112", "WJ9"), new KeyValuePair<string, string>("WJ10112", "WJ8") },
            dupWarnings.Add);
        Assert.Null(duplicate);
        Assert.Single(dupWarnings);

        var blankWarnings = new List<string>();
        var blank = HeroIdentityNormalizer.Capture(
            () => new[] { new KeyValuePair<string, string>("WJ10112", " ") },
            blankWarnings.Add);
        Assert.Null(blank);
        Assert.Single(blankWarnings);
    }

    [Fact]
    public void I13_DeserializesSiblingContractGoldenFixture()
    {
        var fixturePath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..",
            "hero-ai-contract", "fixtures", "v1", "native-hero-identities.json"));
        if (!File.Exists(fixturePath))
            return;

        using var doc = JsonDocument.Parse(File.ReadAllText(fixturePath));
        var caoCao = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(
            doc.RootElement.GetProperty("caoCaoElevenPairs").GetRawText(), WireJson.Options));
        Assert.Equal(11, caoCao.HeroIdentities!.Replacements.Count);
        Assert.Equal("WJ9", caoCao.HeroIdentities.Replacements["WJ10112"]);
        Assert.Equal("WJ0", caoCao.HeroIdentities.Replacements["WJ1029215"]);

        var maChao = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(
            doc.RootElement.GetProperty("maChaoCampaignWj0").GetRawText(), WireJson.Options));
        Assert.Equal("WJ0", maChao.HeroIdentities!.Replacements["WJ11049"]);

        var confirmedEmpty = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(
            doc.RootElement.GetProperty("confirmedEmpty").GetRawText(), WireJson.Options));
        Assert.NotNull(confirmedEmpty.HeroIdentities);
        Assert.Empty(confirmedEmpty.HeroIdentities!.Replacements);

        var omitted = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(
            doc.RootElement.GetProperty("omittedUnavailable").GetRawText(), WireJson.Options));
        Assert.Null(omitted.HeroIdentities);

        var explicitNull = Assert.IsType<DayTick>(JsonSerializer.Deserialize<BridgeEvent>(
            doc.RootElement.GetProperty("explicitNullUnavailable").GetRawText(), WireJson.Options));
        Assert.Null(explicitNull.HeroIdentities);
    }
}
