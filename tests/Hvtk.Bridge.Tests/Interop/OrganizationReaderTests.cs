using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class OrganizationReaderTests
{
    [Fact]
    public void ReadsLiveClansWithHeadAtIndexZeroAndIsolatesSingleClanMemberFailure()
    {
        var clans = OrganizationReader.ReadLiveClans(() => new[]
        {
            new OrganizationReader.RawClan(
                ReadId: () => "GI1001",
                ReadOrderedMembers: () => new[] { "head-H", "member-B", "member-A" }),
            new OrganizationReader.RawClan(
                ReadId: () => "GI1002",
                ReadOrderedMembers: () => throw new InvalidOperationException("partial read")),
            new OrganizationReader.RawClan(
                ReadId: () => "GI1003",
                ReadOrderedMembers: () => Array.Empty<string>()),
        });

        Assert.NotNull(clans);
        Assert.Equal("head-H", clans!["GI1001"].HeadHeroId);
        Assert.Equal(new[] { "head-H", "member-A", "member-B" }, clans["GI1001"].MemberHeroIds);
        Assert.Null(clans["GI1002"].HeadHeroId);
        Assert.Null(clans["GI1002"].MemberHeroIds);
        Assert.Null(clans["GI1003"].HeadHeroId);
        Assert.Empty(clans["GI1003"].MemberHeroIds!);
    }

    [Fact]
    public void PartialEnumerationOrBlankClanIdMarksLiveClansUnavailable()
    {
        static IEnumerable<string> ThrowingSequence()
        {
            yield return "head-H";
            throw new InvalidOperationException("mid-iteration failure");
        }

        var partialClan = OrganizationReader.ReadLiveClans(() => new[]
        {
            new OrganizationReader.RawClan(() => "GI1001", ThrowingSequence),
        });
        Assert.NotNull(partialClan);
        Assert.Null(partialClan!["GI1001"].MemberHeroIds);

        var blankId = OrganizationReader.ReadLiveClans(() => new[]
        {
            new OrganizationReader.RawClan(() => "  ", () => new[] { "head-H" }),
        });
        Assert.Null(blankId);
    }

    [Fact]
    public void ReadsPlayerHouseholdSlotsIndependentlyAndRejectsSelfRetainer()
    {
        var snapshot = OrganizationReader.ReadPlayerHousehold(
            "player-P",
            readRetainers: () => new[] { "retainer-R", "borrowed-B" },
            readBorrowedRetainers: () => throw new InvalidOperationException("dict unavailable"));

        Assert.NotNull(snapshot);
        Assert.Equal("player-P", snapshot!.PrincipalHeroId);
        Assert.Equal(new[] { "borrowed-B", "retainer-R" }, snapshot.RetainerHeroIds);
        Assert.Null(snapshot.BorrowedRetainerHeroIds);

        // Self-retainer invalidates only the corrupted slot.
        var selfCorrupted = OrganizationReader.ReadPlayerHousehold(
            "player-P",
            readRetainers: () => new[] { "player-P" },
            readBorrowedRetainers: () => Array.Empty<string>());
        Assert.NotNull(selfCorrupted);
        Assert.Null(selfCorrupted!.RetainerHeroIds);
        Assert.Empty(selfCorrupted.BorrowedRetainerHeroIds!);

        // Both slots unavailable -> null household snapshot.
        var bothUnavailable = OrganizationReader.ReadPlayerHousehold(
            "player-P",
            readRetainers: () => null,
            readBorrowedRetainers: () => null);
        Assert.Null(bothUnavailable);
    }

    [Fact]
    public void GameMetadataReaderParsesGentryInfoWithoutHeadshipFabrication()
    {
        var temp = Path.Combine(Path.GetTempPath(), "hvtk-gentry-" + Guid.NewGuid().ToString("N"));
        var jsonDir = Path.Combine(temp, "ThreeKingdom_Data", "StreamingAssets", "Json");
        Directory.CreateDirectory(jsonDir);
        try
        {
            File.WriteAllText(Path.Combine(jsonDir, "Hero.json"), "[]");
            File.WriteAllText(Path.Combine(jsonDir, "Ci_City.json"), "[]");
            File.WriteAllText(Path.Combine(jsonDir, "GentryInfo.json"), """
                [
                  {"id":"GI101415","member":"WJ1027515;WJ1027615; WJ1027515 "},
                  {"id":"GI100715","member":""}
                ]
                """);
            var logs = new List<string>();
            var metadata = GameMetadataReader.Read(temp, logs.Add);
            Assert.True(metadata.ScenarioClansComplete);
            Assert.Null(metadata.ScenarioClans["GI101415"].HeadHeroId);
            Assert.Equal(new[] { "WJ1027515", "WJ1027615" }, metadata.ScenarioClans["GI101415"].MemberHeroIds);
            Assert.Empty(metadata.ScenarioClans["GI100715"].MemberHeroIds!);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public void GameMetadataReaderPreservesUncertaintyOnMalformedGentryRows()
    {
        GameMetadata ReadGentry(string gentryJson)
        {
            var temp = Path.Combine(Path.GetTempPath(), "hvtk-gentry-f1-" + Guid.NewGuid().ToString("N"));
            var jsonDir = Path.Combine(temp, "ThreeKingdom_Data", "StreamingAssets", "Json");
            Directory.CreateDirectory(jsonDir);
            try
            {
                File.WriteAllText(Path.Combine(jsonDir, "Hero.json"), "[]");
                File.WriteAllText(Path.Combine(jsonDir, "Ci_City.json"), "[]");
                File.WriteAllText(Path.Combine(jsonDir, "GentryInfo.json"), gentryJson);
                return GameMetadataReader.Read(temp, _ => { });
            }
            finally
            {
                Directory.Delete(temp, recursive: true);
            }
        }

        // 1. Missing 'member' -> clan kept with null (unavailable) member slot.
        var missingMember = ReadGentry("""[{"id":"missing"}]""");
        Assert.True(missingMember.ScenarioClansComplete);
        Assert.Null(missingMember.ScenarioClans["missing"].HeadHeroId);
        Assert.Null(missingMember.ScenarioClans["missing"].MemberHeroIds);

        // 2. Non-string 'member' -> clan kept with null (unavailable) member slot.
        var wrongType = ReadGentry("""[{"id":"wrongType","member":42}]""");
        Assert.True(wrongType.ScenarioClansComplete);
        Assert.Null(wrongType.ScenarioClans["wrongType"].MemberHeroIds);

        // 3. Explicit empty string 'member' -> confirmed empty set.
        var explicitEmpty = ReadGentry("""[{"id":"explicit","member":""}]""");
        Assert.True(explicitEmpty.ScenarioClansComplete);
        Assert.Empty(explicitEmpty.ScenarioClans["explicit"].MemberHeroIds!);

        // 4. Missing 'id' -> whole scenario map marked unavailable (ScenarioClansComplete = false).
        var omittedId = ReadGentry("""[{"member":"omitted"}]""");
        Assert.False(omittedId.ScenarioClansComplete);

        // 5. Combined probe -> whole map unavailable because one row lacks identity.
        var combined = ReadGentry("""
            [
              {"id":"missing"},
              {"id":"wrongType","member":42},
              {"id":"explicit","member":""},
              {"member":"omitted"}
            ]
            """);
        Assert.False(combined.ScenarioClansComplete);
        Assert.Null(combined.ScenarioClans["missing"].MemberHeroIds);
        Assert.Null(combined.ScenarioClans["wrongType"].MemberHeroIds);
        Assert.Empty(combined.ScenarioClans["explicit"].MemberHeroIds!);
    }
}
