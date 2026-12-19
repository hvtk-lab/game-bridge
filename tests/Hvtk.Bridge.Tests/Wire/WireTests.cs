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
        // Workshop CI still consumes the pinned v1 fixture bundle.
        var directory = Path.Combine(AppContext.BaseDirectory, "fixtures");
        var legacy = !File.Exists(Path.Combine(directory, "bridge-sync-session-request.json"));
        var sync = RoundTrip<SessionSyncRequest>(legacy ? "session-sync-request.json" : "bridge-sync-session-request.json");
        Assert.NotNull(sync.SessionEpoch);
        Assert.Null(sync.Campaign.BranchId);
        Assert.Equal(sync.SessionEpoch, RoundTrip<SessionSyncResponse>(legacy ? "session-sync-response.json" : "server-sync-session-response.json").SessionEpoch);
        var events = RoundTrip<EventBatch>(legacy ? "event-batch-request.json" : "bridge-send-events-request.json");
        Assert.Equal(1L, events.BatchSequence);
        Assert.Collection(events.Events, e => Assert.IsType<DayTick>(e), e => Assert.IsType<BattleEnded>(e),
            e => Assert.IsType<PlayerDecision>(e));
        Assert.True(RoundTrip<EventAck>(legacy ? "event-batch-ack-response.json" : "server-event-ack-response.json").Accepted);
        var commands = RoundTrip<CommandBatch>(legacy ? "command-batch-response.json" : "server-command-batch-response.json");
        Assert.Collection(commands.Commands, c => Assert.IsType<AdjustRelationMetrics>(c), c => Assert.IsType<SetRelation>(c),
            c => Assert.IsType<ShowNotification>(c), c => Assert.IsType<PromptPlayerChoice>(c));
        Assert.NotNull(RoundTrip<CommandAck>(legacy ? "command-ack-request.json" : "bridge-ack-commands-request.json").AppliedGameDay);
        if (legacy)
            return;

        Assert.Equal(HeroRelationType.SWORN_BOND, ((SetRelation)commands.Commands[1]).RelationType);
        var request = RoundTrip<SetPlayerCrushRequest>("bridge-set-crush-request.json");
        var status = RoundTrip<PlayerCrushStatus>("player-crush-status-dto.json");
        Assert.Equal(request.HeroId, status.HeroId);
        Assert.Contains(request.HeroId, RoundTrip<PlayerCrushes>("player-crushes-dto.json").CrushHeroIds);

        var json = File.ReadAllText(Path.Combine(directory, "social-overview-dto.json"));
        var overview = JsonSerializer.Deserialize<SocialJournal>(json, WireJson.Options)!;
        // The bridge consumes the social fields only. Server status belongs to the dashboard.
        var expected = JsonNode.Parse(json)!.AsObject();
        Assert.True(expected.Remove("status"));
        Assert.True(JsonNode.DeepEquals(expected, JsonSerializer.SerializeToNode(overview, WireJson.Options)));
        var relationship = Assert.Single(overview.Relationships);
        Assert.Equal(HeroRelationType.HOSTILE, relationship.RelationType);
        Assert.Equal("GRUDGE", relationship.RelationLevel);
        var entry = Assert.Single(overview.RecentEvents);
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

    [Fact]
    public void RoundTripsHostileRelationNegativeMetricsAndOptionalRelationLevel()
    {
        var snapshot = new HeroSnapshot
        {
            HeroId = "hero_caocao",
            Name = "Cao Cao",
            NativePlayerMetrics = new RelationMetrics(Favor: -193, Respect: 0, Gratitude: 0, Approval: 0),
            PlayerRelation = HeroRelationType.HOSTILE,
            NativeRelations = new Dictionary<string, HeroRelationType>
            {
                ["hero_dongzhuo"] = HeroRelationType.HOSTILE,
            },
        };
        var snapshotJson = JsonSerializer.Serialize(snapshot, WireJson.Options);
        Assert.Contains("\"HOSTILE\"", snapshotJson);
        Assert.Contains("-193", snapshotJson);
        var decodedSnapshot = JsonSerializer.Deserialize<HeroSnapshot>(snapshotJson, WireJson.Options)!;
        Assert.Equal(HeroRelationType.HOSTILE, decodedSnapshot.PlayerRelation);
        Assert.Equal(-193, decodedSnapshot.NativePlayerMetrics.Favor);
        Assert.Equal(HeroRelationType.HOSTILE, decodedSnapshot.NativeRelations["hero_dongzhuo"]);

        var journal = new SocialJournal
        {
            Relationships = new[]
            {
                new SocialRelationship(
                    new HeroRef("hero_player", "Player"),
                    new HeroRef("hero_caocao", "Cao Cao"),
                    HeroRelationType.HOSTILE,
                    new RelationMetrics(Favor: -193),
                    RelationLevel: "GRUDGE"),
            },
        };
        var journalJson = JsonSerializer.Serialize(journal, WireJson.Options);
        var decodedJournal = JsonSerializer.Deserialize<SocialJournal>(journalJson, WireJson.Options)!;
        Assert.Equal(HeroRelationType.HOSTILE, decodedJournal.Relationships[0].RelationType);
        Assert.Equal("GRUDGE", decodedJournal.Relationships[0].RelationLevel);

        const string legacyJournalJson = """
            {"relationships":[
              {"heroA":{"heroId":"a","name":"A"},"heroB":{"heroId":"b","name":"B"},
               "relationType":"FRIEND","metrics":{"favor":320,"respect":0,"gratitude":0,"approval":0}}
            ]}
            """;
        var legacy = JsonSerializer.Deserialize<SocialJournal>(legacyJournalJson, WireJson.Options)!;
        Assert.Null(legacy.Relationships[0].RelationLevel);
    }

    [Fact]
    public void RolesFromRelationsKeepsOnlyDirectionalFamilyAndBondRoles()
    {
        var roles = NativeSocialCapture.RolesFromRelations(new Dictionary<string, HeroRelationType>
        {
            ["WJ1012302"] = HeroRelationType.CHILDREN,
            ["father"] = HeroRelationType.FATHER,
            ["mother"] = HeroRelationType.MOTHER,
            ["brother"] = HeroRelationType.BROTHER,
            ["sister"] = HeroRelationType.SISTER,
            ["spouse"] = HeroRelationType.SPOUSE,
            ["sworn"] = HeroRelationType.SWORN_BOND,
            ["swornSibling"] = HeroRelationType.SWORN_SIBLING,
            ["lover"] = HeroRelationType.LOVER,
            ["guoTu"] = HeroRelationType.HOSTILE,
            ["friend"] = HeroRelationType.FRIEND,
            ["WJ10008"] = HeroRelationType.CHILD,
            [""] = HeroRelationType.SPOUSE,
        }, "WJ10008");

        Assert.Equal(new[] { NativePartnerRole.CHILD }, roles["WJ1012302"]);
        Assert.Equal(new[] { NativePartnerRole.FATHER }, roles["father"]);
        Assert.Equal(new[] { NativePartnerRole.MOTHER }, roles["mother"]);
        Assert.Equal(new[] { NativePartnerRole.BROTHER }, roles["brother"]);
        Assert.Equal(new[] { NativePartnerRole.SISTER }, roles["sister"]);
        Assert.Equal(new[] { NativePartnerRole.SPOUSE }, roles["spouse"]);
        Assert.Equal(new[] { NativePartnerRole.SWORN }, roles["sworn"]);
        Assert.Equal(new[] { NativePartnerRole.SWORN }, roles["swornSibling"]);
        Assert.Equal(new[] { NativePartnerRole.LOVER }, roles["lover"]);
        Assert.Equal(9, roles.Count);
    }

    [Fact]
    public void RoundTripsNativeSocialAndDayTickPartnerNames()
    {
        var tick = new DayTick(new GameDate(201, 2, 12), new[]
        {
            new HeroSnapshot
            {
                HeroId = "WJ10158",
                Name = "Guo Tu",
                NativeSocial = new NativeSocial(
                    PlayerProgress: new NativePlayerProgress(StageCode: 0, Level: -3, Total: -350),
                    OutgoingLevels: new Dictionary<string, int> { ["WJ10008"] = -3, ["zero"] = 0 },
                    RolesByPartner: new Dictionary<string, IReadOnlyList<NativePartnerRole>>
                    {
                        ["WJ10008"] = new[] { NativePartnerRole.CHILD },
                    }),
            },
        })
        { PartnerNames = new Dictionary<string, string> { ["WJ1012302"] = "Zhang Xiong" } };

        var json = JsonSerializer.Serialize(new EventBatch("campaign", new BridgeEvent[] { tick }), WireJson.Options);
        Assert.Contains("\"stageCode\":0", json);
        Assert.Contains("\"WJ10008\":-3", json);
        Assert.Contains("\"zero\":0", json);
        Assert.Contains("\"partnerNames\":{\"WJ1012302\":\"Zhang Xiong\"}", json);

        var decoded = Assert.IsType<DayTick>(JsonSerializer.Deserialize<EventBatch>(json, WireJson.Options)!.Events[0]);
        var social = Assert.Single(decoded.Heroes).NativeSocial!;
        Assert.Equal(-3, social.OutgoingLevels!["WJ10008"]);
        Assert.Equal(0, social.PlayerProgress!.StageCode);
        Assert.Equal("Zhang Xiong", decoded.PartnerNames!["WJ1012302"]);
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
