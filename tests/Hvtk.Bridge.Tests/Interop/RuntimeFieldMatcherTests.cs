using System.Reflection;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class RuntimeFieldMatcherTests
{
    private sealed class FakeNativeState
    {
        public List<string> Friends { get; } = new();
        public List<string> Spouses { get; } = new();
        public List<string> EmptyA { get; } = new();
        public List<string> EmptyB { get; } = new();
        public Dictionary<string, int> Sworn { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, int> Lover { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, int> RelationLevels { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, int> AltDict { get; } = new(StringComparer.Ordinal);
        public List<string> BrokenGetter => throw new InvalidOperationException("Native pointer is null.");
    }

    private sealed record Sample(FakeNativeState State, string PartnerId);

    private static bool MatchesState(PropertyInfo property, FakeNativeState state, string partnerId)
    {
        if (!RuntimeFieldMatcher.TryGetValue<object>(property, state, out var raw))
            return false;
        return raw switch
        {
            List<string> list => list.Contains(partnerId),
            Dictionary<string, int> dict => dict.ContainsKey(partnerId),
            _ => false,
        };
    }

    [Fact]
    public void MetadataModeSelectsUniqueWinnerAcrossCandidateTypes()
    {
        var heroA = new FakeNativeState();
        heroA.Sworn["b"] = 100;
        var heroB = new FakeNativeState();
        heroB.Sworn["a"] = 100;
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>), typeof(Dictionary<string, int>) },
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId));

        Assert.True(result.IsVerified);
        Assert.Equal(DiscoveryMode.Metadata, result.Mode);
        Assert.Equal(nameof(FakeNativeState.Sworn), result.Property?.Name);
        Assert.Equal(2, result.Score);
        Assert.Equal(2, result.SampleCount);
        Assert.Contains("Sworn=2", result.Diagnostics);
    }

    [Fact]
    public void MetadataModeRejectsTieWithoutGuessing()
    {
        var heroA = new FakeNativeState();
        heroA.Spouses.Add("b");
        heroA.Friends.Add("b");
        var heroB = new FakeNativeState();
        heroB.Spouses.Add("a");
        heroB.Friends.Add("a");
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            typeof(List<string>),
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId));

        Assert.False(result.IsVerified);
        Assert.Null(result.Property);
        Assert.Equal(DiscoveryMode.Unverified, result.Mode);
        Assert.Equal(2, result.Score);
    }

    [Fact]
    public void NegativeSamplesBreakPositiveTieBetweenMirroredProperties()
    {
        var heroA = new FakeNativeState();
        heroA.Spouses.Add("b");
        heroA.Friends.Add("b");
        heroA.Friends.Add("child_a");
        var heroB = new FakeNativeState();
        heroB.Spouses.Add("a");
        heroB.Friends.Add("a");
        heroB.Friends.Add("child_b");
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };
        var negativeSamples = new[] { new Sample(heroA, "child_a"), new Sample(heroB, "child_b") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>) },
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            negativeSamples: negativeSamples);

        Assert.True(result.IsVerified);
        Assert.Equal(DiscoveryMode.Metadata, result.Mode);
        Assert.Equal(nameof(FakeNativeState.Spouses), result.Property?.Name);
        Assert.Equal(2, result.Score);
        Assert.Contains("Friends=2-2", result.Diagnostics);
    }

    [Fact]
    public void NegativeFalsePositivesCanErasePositiveLead()
    {
        var heroA = new FakeNativeState();
        heroA.Spouses.Add("b");
        heroA.Spouses.Add("child_a");
        var heroB = new FakeNativeState();
        heroB.Spouses.Add("a");
        heroB.Spouses.Add("child_b");
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };
        var negativeSamples = new[] { new Sample(heroA, "child_a"), new Sample(heroB, "child_b") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>) },
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            negativeSamples: negativeSamples);

        Assert.False(result.IsVerified);
        Assert.Null(result.Property);
        Assert.Equal(DiscoveryMode.Unverified, result.Mode);
        Assert.Contains("Spouses=2-2", result.Diagnostics);
    }

    [Fact]
    public void DictionaryPreferredOverListWhenScoresTieExactly()
    {
        var heroA = new FakeNativeState();
        heroA.Spouses.Add("b");
        heroA.Sworn["b"] = 100;
        var heroB = new FakeNativeState();
        heroB.Spouses.Add("a");
        heroB.Sworn["a"] = 100;
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>), typeof(Dictionary<string, int>) },
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId));

        Assert.True(result.IsVerified);
        Assert.Equal(DiscoveryMode.Metadata, result.Mode);
        Assert.Equal(nameof(FakeNativeState.Sworn), result.Property?.Name);
        Assert.Equal(nameof(FakeNativeState.Spouses), result.SecondaryProperty?.Name);
        Assert.Contains("Spouses=2 (List`1)", result.Diagnostics);
    }

    [Fact]
    public void ExcludedPropertyIsSkippedDuringDiscovery()
    {
        var heroA = new FakeNativeState();
        heroA.Sworn["b"] = 100;
        heroA.Spouses.Add("b");
        var heroB = new FakeNativeState();
        heroB.Sworn["a"] = 100;
        heroB.Spouses.Add("a");
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };

        var swornProperty = typeof(FakeNativeState).GetProperty(nameof(FakeNativeState.Sworn))!;
        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>), typeof(Dictionary<string, int>) },
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            new[] { swornProperty });

        Assert.True(result.IsVerified);
        Assert.Equal(DiscoveryMode.Metadata, result.Mode);
        Assert.Equal(nameof(FakeNativeState.Spouses), result.Property?.Name);
    }

    [Fact]
    public void LowSampleMetadataTriggersFallbackAndSelectsUnambiguousMatch()
    {
        var heroA = new FakeNativeState();
        heroA.Spouses.Add("b");
        var metadataSamples = new[] { new Sample(heroA, "b") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>), typeof(Dictionary<string, int>) },
            metadataSamples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            fallbackSampleProvider: () => metadataSamples);

        Assert.True(result.IsVerified);
        Assert.Equal(DiscoveryMode.Fallback, result.Mode);
        Assert.Equal(nameof(FakeNativeState.Spouses), result.Property?.Name);
        Assert.Equal(1, result.Score);
    }

    [Fact]
    public void ZeroMetadataSamplesUseLiveFallbackSamplesWhenAvailable()
    {
        var liveHero = new FakeNativeState();
        liveHero.Sworn["npc1"] = 150;
        var metadataSamples = Array.Empty<Sample>();

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(List<string>), typeof(Dictionary<string, int>) },
            metadataSamples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            fallbackSampleProvider: () => new[] { new Sample(liveHero, "npc1") });

        Assert.True(result.IsVerified);
        Assert.Equal(DiscoveryMode.Fallback, result.Mode);
        Assert.Equal(nameof(FakeNativeState.Sworn), result.Property?.Name);
    }

    [Fact]
    public void FallbackNeverGuessesBetweenTiedEmptyProperties()
    {
        var emptyHero = new FakeNativeState();
        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            typeof(List<string>),
            Array.Empty<Sample>(),
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            fallbackSampleProvider: () => new[] { new Sample(emptyHero, "missing") });

        Assert.False(result.IsVerified);
        Assert.Null(result.Property);
        Assert.Equal(DiscoveryMode.Unverified, result.Mode);
        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void FallbackVerificationGateCanRejectUnverifiedCandidate()
    {
        var heroA = new FakeNativeState();
        heroA.Friends.Add("b");
        var singleSample = new[] { new Sample(heroA, "b") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            typeof(List<string>),
            singleSample,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId),
            fallbackSampleProvider: () => singleSample,
            fallbackAccept: (prop, _, _) => prop.Name == nameof(FakeNativeState.Spouses));

        Assert.False(result.IsVerified);
        Assert.Null(result.Property);
        Assert.Equal(DiscoveryMode.Unverified, result.Mode);
    }

    [Fact]
    public void ThrowingPropertyGetterDoesNotCrashDiscovery()
    {
        var heroA = new FakeNativeState();
        heroA.Spouses.Add("b");
        var heroB = new FakeNativeState();
        heroB.Spouses.Add("a");
        var samples = new[] { new Sample(heroA, "b"), new Sample(heroB, "a") };

        var result = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            typeof(List<string>),
            samples,
            static (prop, sample) => MatchesState(prop, sample.State, sample.PartnerId));

        Assert.True(result.IsVerified);
        Assert.Equal(nameof(FakeNativeState.Spouses), result.Property?.Name);
    }

    [Fact]
    public void InteropHealthReportClassifiesOkPartialAndDegradedStates()
    {
        var allHooks = new HookHealthSummary(true, true, true, 4, 4, Array.Empty<string>());
        var swornOk = new BondBindingHealth(HeroRelationType.SWORN_SIBLING, DiscoveryMode.Metadata, "CBNFNNLDMML", "Dictionary`2", "NIJKHODDONC", 12, 12, 12);
        var spouseOk = new BondBindingHealth(HeroRelationType.SPOUSE, DiscoveryMode.Fallback, "FPJAGEALKBM", "List`1", "IEIDLMDKKDB", 2, 2, 2);
        var spouseUnverified = new BondBindingHealth(HeroRelationType.SPOUSE, DiscoveryMode.Unverified, null, null, null, 0, 0, 0);

        var ok = new InteropHealthReport(
            allHooks, "1001", true, "S01", "190-01-01", 800, 650, 800, 110,
            true, null, true, null, true, true, "en", true, null, swornOk, spouseOk);
        Assert.Equal("OK", ok.Status);
        Assert.False(ok.ShouldWarn);
        Assert.Contains("status=OK", ok.FormatEnterWorldSummary());
        Assert.Contains("sworn:metadata(CBNFNNLDMML/NIJKHODDONC)", ok.FormatEnterWorldSummary());
        Assert.Contains("spouse:fallback(FPJAGEALKBM/IEIDLMDKKDB)", ok.FormatEnterWorldSummary());

        var partial = ok with { Spouse = spouseUnverified };
        Assert.Equal("PARTIAL", partial.Status);
        Assert.True(partial.ShouldWarn);
        Assert.Contains("spouse:unverified(<none>/<none>)", partial.FormatEnterWorldSummary());

        var degradedHooks = new HookHealthSummary(true, true, true, 3, 4, new[] { "Wa_Controller.EndWar" });
        var degraded = ok with { Hooks = degradedHooks };
        Assert.Equal("DEGRADED", degraded.Status);
        Assert.True(degraded.ShouldWarn);
        Assert.Contains("missing=[Wa_Controller.EndWar]", degraded.FormatEnterWorldSummary());

        var levelsOk = new BondBindingHealth(HeroRelationType.HOSTILE, DiscoveryMode.Metadata, "CDGIJNJECOF", "Dictionary`2", null, 12, 12, 0);
        var withLevelsOk = ok with { RelationLevels = levelsOk };
        Assert.Equal("OK", withLevelsOk.Status);
        Assert.Contains("levels:metadata(CDGIJNJECOF/<none>)", withLevelsOk.FormatEnterWorldSummary());

        var levelsUnverified = new BondBindingHealth(HeroRelationType.HOSTILE, DiscoveryMode.Unverified, null, null, null, 0, 0, 0);
        var withLevelsPartial = ok with { RelationLevels = levelsUnverified };
        Assert.Equal("PARTIAL", withLevelsPartial.Status);
    }

    [Fact]
    public void DiscoversRelationLevelDictionaryWithNegativeAndPositiveSamplesExcludingSworn()
    {
        var heroA = new FakeNativeState();
        heroA.Sworn["sworn_ally"] = 100;
        heroA.RelationLevels["dong_zhuo"] = -2;
        heroA.RelationLevels["liu_bei"] = 2;

        var heroB = new FakeNativeState();
        heroB.Lover["diao_chan"] = 100;
        heroB.RelationLevels["cao_cao"] = -3;

        var swornProperty = typeof(FakeNativeState).GetProperty(nameof(FakeNativeState.Sworn))!;
        var samples = new[]
        {
            (State: heroA, Partner: "dong_zhuo", ExpectNegative: true),
            (State: heroA, Partner: "liu_bei", ExpectNegative: false),
            (State: heroB, Partner: "cao_cao", ExpectNegative: true),
        };

        var metadataResult = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(Dictionary<string, int>) },
            samples,
            static (prop, sample) =>
                RuntimeFieldMatcher.TryGetValue<Dictionary<string, int>>(prop, sample.State, out var dict) &&
                dict != null &&
                dict.TryGetValue(sample.Partner, out var level) &&
                (sample.ExpectNegative ? level <= -2 : level != 0),
            new[] { swornProperty });

        Assert.True(metadataResult.IsVerified);
        Assert.Equal(DiscoveryMode.Metadata, metadataResult.Mode);
        Assert.Equal(nameof(FakeNativeState.RelationLevels), metadataResult.Property?.Name);
        Assert.Equal(3, metadataResult.Score);

        var fallbackResult = RuntimeFieldMatcher.DiscoverProperty(
            typeof(FakeNativeState),
            new[] { typeof(Dictionary<string, int>) },
            Array.Empty<(FakeNativeState State, string Partner, bool ExpectNegative)>(),
            static (prop, sample) =>
                RuntimeFieldMatcher.TryGetValue<Dictionary<string, int>>(prop, sample.State, out var dict) &&
                dict != null &&
                dict.TryGetValue(sample.Partner, out var level) &&
                level <= -2,
            new[] { swornProperty },
            fallbackSampleProvider: () => new[] { (State: heroA, Partner: "dong_zhuo", ExpectNegative: true) });

        Assert.True(fallbackResult.IsVerified);
        Assert.Equal(DiscoveryMode.Fallback, fallbackResult.Mode);
        Assert.Equal(nameof(FakeNativeState.RelationLevels), fallbackResult.Property?.Name);
    }
}
