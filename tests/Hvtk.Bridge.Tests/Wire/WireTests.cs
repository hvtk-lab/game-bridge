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
