using Hvtk.Bridge.Wire;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class WireTests
{
    [Fact]
    public void MatchesAllCanonicalKotlinFixtures()
    {
        var sync = RoundTrip<SessionSyncRequest>("session-sync-request.json");
        Assert.NotNull(sync.SessionEpoch);
        Assert.Null(sync.Campaign.BranchId);
        Assert.Equal(sync.SessionEpoch, RoundTrip<SessionSyncResponse>("session-sync-response.json").SessionEpoch);
        var events = RoundTrip<EventBatch>("event-batch-request.json");
        Assert.Equal(1L, events.BatchSequence);
        Assert.Collection(events.Events, e => Assert.IsType<DayTick>(e), e => Assert.IsType<BattleEnded>(e),
            e => Assert.IsType<PlayerDecision>(e));
        Assert.True(RoundTrip<EventAck>("event-batch-ack-response.json").Accepted);
        var commands = RoundTrip<CommandBatch>("command-batch-response.json");
        Assert.Collection(commands.Commands, c => Assert.IsType<AdjustRelationMetrics>(c), c => Assert.IsType<SetRelation>(c),
            c => Assert.IsType<ShowNotification>(c), c => Assert.IsType<PromptPlayerChoice>(c));
        Assert.NotNull(RoundTrip<CommandAck>("command-ack-request.json").AppliedGameDay);
    }

    [Fact]
    public void ReadsStructuredJournalEventFromContract()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "fixtures", "social-overview-dto.json");
        // The pinned 1.0 bundle predates the social overview fixture.
        if (!File.Exists(path))
            return;

        using var overview = JsonDocument.Parse(File.ReadAllText(path));
        var entry = Assert.Single(overview.RootElement.GetProperty("recentEvents").EnumerateArray())
            .Deserialize<SocialEvent>(WireJson.Options)!;
        Assert.Equal("HIGH_COMPATIBILITY", entry.PrimaryReason?.Code);
        Assert.Equal("24", entry.PrimaryReason?.Params["score"]);
        var detail = Assert.Single(entry.ReasonDetails);
        Assert.Equal("SHARED_HOBBY", detail.Code);
        Assert.Equal("Poetry", detail.Params["hobby"]);
    }

    [Fact]
    public void ReadsJournalTemplatesAndLegacyDescriptionsTogether()
    {
        const string json = """
            {"recentEvents":[
              {"id":1,"date":{"year":196,"month":6,"day":21},"category":"SOCIAL","description":"Legacy text"},
              {"id":2,"date":{"year":196,"month":6,"day":22},"category":"SOCIAL","description":"Rendered text",
               "localizedDescription":{"templateKey":"journal.harmony","params":{
                 "first":{"type":"hero","heroId":"NWJ0","fallbackName":"Lỗ Hưng"},
                 "delta":{"type":"text","value":"24"}}}}
            ]}
            """;
        var events = JsonSerializer.Deserialize<SocialJournal>(json, WireJson.Options)!.RecentEvents;
        Assert.Equal("Legacy text", events[0].Description);
        Assert.Null(events[0].LocalizedDescription);
        var localized = Assert.IsType<LocalizedText>(events[1].LocalizedDescription);
        Assert.Equal("journal.harmony", localized.TemplateKey);
        Assert.Equal("Lỗ Hưng", localized.Params["first"].FallbackName);
        Assert.Equal("24", localized.Params["delta"].Value);

        var legacyJournal = JsonSerializer.Deserialize<SocialJournal>(json, WireJson.Options)!;
        Assert.False(legacyJournal.IsCrush);
        Assert.Empty(legacyJournal.CrushHeroIds);

        const string crushJson = """{"isCrush":true,"crushHeroIds":["hero_a","hero_b"]}""";
        var crushJournal = JsonSerializer.Deserialize<SocialJournal>(crushJson, WireJson.Options)!;
        Assert.True(crushJournal.IsCrush);
        Assert.Equal(new[] { "hero_a", "hero_b" }, crushJournal.CrushHeroIds);
    }

    [Fact]
    public void ReadsSocialEventReasonFieldsAndDefaultsLegacyPayloads()
    {
        const string json = """
            {"recentEvents":[
              {"id":1,"date":{"year":190,"month":3,"day":15},"category":"SOCIAL","description":"Legacy event"},
              {"id":2,"date":{"year":190,"month":4,"day":1},"category":"MILESTONE","description":"Sworn oath",
               "primaryReason":{"code":"SWORN_FORMED","params":{"score":"24"}},
               "reasonDetails":[{"code":"POINTS","params":{"value":"1120"}},{"code":"COMPAT","params":{"value":"28"}}]}
            ]}
            """;

        var journal = JsonSerializer.Deserialize<SocialJournal>(json, WireJson.Options)!;
        Assert.Equal(2, journal.RecentEvents.Count);

        Assert.Null(journal.RecentEvents[0].PrimaryReason?.Code);
        Assert.Empty(journal.RecentEvents[0].ReasonDetails);

        Assert.Equal("SWORN_FORMED", journal.RecentEvents[1].PrimaryReason?.Code);
        Assert.Equal("24", journal.RecentEvents[1].PrimaryReason?.Params["score"]);
        Assert.Equal(new[] { "POINTS", "COMPAT" }, journal.RecentEvents[1].ReasonDetails.Select(d => d.Code));
        Assert.Equal(new[] { "1120", "28" }, journal.RecentEvents[1].ReasonDetails.Select(d => d.Params["value"]));

        var reserialized = JsonSerializer.Serialize(journal.RecentEvents[1], WireJson.Options);
        var roundTripped = JsonSerializer.Deserialize<SocialEvent>(reserialized, WireJson.Options)!;
        Assert.Equal("SWORN_FORMED", roundTripped.PrimaryReason?.Code);
        Assert.Equal("24", roundTripped.PrimaryReason?.Params["score"]);
        Assert.Equal(new[] { "POINTS", "COMPAT" }, roundTripped.ReasonDetails.Select(d => d.Code));
        Assert.Equal(new[] { "1120", "28" }, roundTripped.ReasonDetails.Select(d => d.Params["value"]));
    }

    [Fact]
    public void RoundTripsPlayerCrushPayloads()
    {
        var reqJson = JsonSerializer.Serialize(new SetPlayerCrushRequest("hero_diaochan", true), WireJson.Options);
        Assert.Contains("\"heroId\":\"hero_diaochan\"", reqJson);
        Assert.Contains("\"isCrush\":true", reqJson);

        var status = JsonSerializer.Deserialize<PlayerCrushStatus>(
            """{"heroId":"hero_diaochan","isCrush":true,"crushHeroIds":["hero_diaochan"]}""",
            WireJson.Options)!;
        Assert.Equal("hero_diaochan", status.HeroId);
        Assert.True(status.IsCrush);
        Assert.Equal(new[] { "hero_diaochan" }, status.CrushHeroIds);

        var list = JsonSerializer.Deserialize<PlayerCrushes>(
            """{"crushHeroIds":["hero_diaochan"]}""",
            WireJson.Options)!;
        Assert.Equal(new[] { "hero_diaochan" }, list.CrushHeroIds);
    }

    [Fact]
    public void SkipsUnknownCommandWithoutLosingFollowingCommand()
    {
        const string json = """
            {"schemaVersion":1,"campaignKey":"x","commands":[
              {"type":"future","commandId":"c1","opaque":1},
              {"type":"adjust_relation_metrics","commandId":"c2","pair":{"heroA":"a","heroB":"b"}}
            ]}
            """;
        var batch = JsonSerializer.Deserialize<CommandBatch>(json, WireJson.Options)!;
        Assert.Equal("future", Assert.IsType<UnknownCommand>(batch.Commands[0]).Type);
        Assert.Equal(new RelationMetrics(), Assert.IsType<AdjustRelationMetrics>(batch.Commands[1]).Delta);
    }

    private static T RoundTrip<T>(string name)
    {
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name));
        var value = JsonSerializer.Deserialize<T>(expected, WireJson.Options)!;
        var actual = JsonSerializer.Serialize(value, WireJson.Options);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"{name}: {actual}");
        return value;
    }
}
