using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class WireTests
{
    [Fact]
    public void FamilyReplayKeepsUnavailableDistinctFromEmpty()
    {
        var batch = RoundTrip<EventBatch>("family-replay.json");
        var ticks = batch.Events.Cast<DayTick>().ToArray();
        Assert.Equal(new[] { 100, 101, 102 }, ticks.Select(t => t.Date.GameDay));
        foreach (var tick in ticks)
        {
            var child = tick.Heroes.Single(h => h.HeroId == "child-A").NativeSocial!;
            var parent = tick.Heroes.Single(h => h.HeroId == "parent-B").NativeSocial!;
            Assert.Equal("parent-B", Assert.Single(child.ScenarioFamily!.Fathers!));
            Assert.Equal("child-A", Assert.Single(parent.LiveFamily!.Children!));
            Assert.Null(parent.ScenarioFamily);
            Assert.Equal(SiblingRole.SIBLING, child.LiveFamily!.Siblings!["sibling-C"]);
            Assert.Equal(0, child.LiveFamily.UnknownRoleCodes!["other-D"]);
            Assert.Empty(child.LiveFamily.Mothers!);
        }
        Assert.Equal("parent-B", Assert.Single(ticks[0].Heroes[0].NativeSocial!.LiveFamily!.Fathers!));
        Assert.Null(ticks[1].Heroes[0].NativeSocial!.LiveFamily!.Fathers);
        Assert.Empty(ticks[2].Heroes[0].NativeSocial!.LiveFamily!.Fathers!);
    }

    [Fact]
    public void FailedLegacyReadCannotReplaceStoredCountersWithZero()
    {
        Assert.Throws<InvalidOperationException>(() =>
            LegacyPlayerMetrics.Resolve("npc", "player", null, "npc",
                (_, _) => throw new InvalidOperationException()));
        Assert.Equal(new RelationMetrics(), LegacyPlayerMetrics.Resolve("npc", "player", null,
            "npc", (_, _) => new RelationMetrics()));
    }

    [Fact]
    public void MatchesAllCanonicalKotlinFixtures()
    {
        // Workshop CI still consumes the pinned v1 fixture bundle.
        var directory = Path.Combine(AppContext.BaseDirectory, "fixtures");
        var legacy = !File.Exists(Path.Combine(directory, "bridge-sync-session-request.json"));
        var sync = RoundTrip<SessionSyncRequest>(legacy ? "session-sync-request.json" : "bridge-sync-session-request.json");
        Assert.NotNull(sync.SessionEpoch);
        Assert.Null(sync.Campaign.BranchId);
        if (!legacy)
            Assert.Equal(WireProtocol.Version, sync.SchemaVersion);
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

        Assert.Equal(BondType.SWORN_BOND, ((SetRelation)commands.Commands[1]).Relation);
        var request = RoundTrip<SetPlayerCrushRequest>("bridge-set-crush-request.json");
        var status = RoundTrip<PlayerCrushStatus>("player-crush-status-dto.json");
        Assert.Equal(request.HeroId, status.HeroId);
        Assert.Contains(request.HeroId, RoundTrip<PlayerCrushes>("player-crushes-dto.json").CrushHeroIds);

        var journal = RoundTrip<SocialJournal>("social-journal-dto.json");
        var lookup = Assert.IsType<SocialLookup>(journal.Lookup);
        Assert.Equal("hero_principal", lookup.SelectedHeroId);
        Assert.Equal("hero_principal", lookup.ViewerHeroId);
        Assert.Equal(3, lookup.Rows.Count);
        Assert.Null(lookup.Rows[0].Score);
        Assert.Equal(LookupFactCode.BorrowedRetainer, lookup.Rows[0].Facts[0].Code);
        Assert.Equal(LookupFactCode.ClanAffiliation, lookup.Rows[0].Facts[1].Code);
        var kinSworn = Assert.Single(lookup.Rows, r => r.Partner.HeroId == "hero_kin_sworn");
        Assert.NotNull(kinSworn.Score);
        Assert.Equal(0, kinSworn.Score!.Metrics.Favor);
        Assert.Equal(LookupPartnerStatus.DECEASED, kinSworn.PartnerStatus);
        Assert.Equal(FamilyEvidenceSource.CURATED_HISTORICAL, kinSworn.Facts[2].Source);
        var scenarioClan = Assert.Single(kinSworn.Facts, f => f.Code == LookupFactCode.Clanmate);
        Assert.Equal(LookupFactStatus.AT_SCENARIO_START, scenarioClan.Status);
        Assert.Equal(new[] { LookupFilter.BONDS, LookupFilter.FAMILY }, kinSworn.Filters);
        Assert.DoesNotContain(LookupFilter.CLAN, kinSworn.Filters);
        Assert.Equal(LookupPartnerStatus.NOT_IN_PLAY, lookup.Rows[2].PartnerStatus);
        Assert.Equal(LookupFactStatus.LAST_KNOWN, lookup.Rows[2].Facts[1].Status);
        Assert.Equal(new[] { LookupCoverageNotice.HOUSEHOLD_INCOMPLETE }, lookup.CoverageNotices);
        Assert.False(journal.CanMarkCrush);
        var entry = Assert.Single(journal.RecentEvents);
        Assert.Equal("journal.harmony.kinship", entry.LocalizedDescription?.TemplateKey);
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
    public void SetRelationRejectsBloodRelativeRoles()
    {
        const string json = """
            {"type":"set_relation","commandId":"c1","pair":{"heroA":"a","heroB":"b"},"relation":"FATHER"}
            """;
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ServerCommand>(json, WireJson.Options));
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
    public void RoundTripsThreeAxisSocialRelationshipAndNegativeMetrics()
    {
        var snapshot = new HeroSnapshot
        {
            HeroId = "hero_caocao",
            Name = "Cao Cao",
            NativePlayerMetrics = new RelationMetrics(Favor: -193, Respect: 0, Gratitude: 0, Approval: 0),
        };
        var snapshotJson = JsonSerializer.Serialize(snapshot, WireJson.Options);
        Assert.Contains("-193", snapshotJson);
        var decodedSnapshot = JsonSerializer.Deserialize<HeroSnapshot>(snapshotJson, WireJson.Options)!;
        Assert.Equal(-193, decodedSnapshot.NativePlayerMetrics.Favor);

        var journal = new SocialJournal
        {
            Lookup = new SocialLookup(
                SelectedHeroId: "hero_player",
                ViewerHeroId: "hero_player",
                Rows: new[]
                {
                    new SocialLookupRow(
                        new HeroRef("hero_caocao", "Cao Cao"),
                        LookupPartnerStatus.ACTIVE,
                        new SocialLookupScore(new RelationMetrics(Favor: -193), RelationLevel: RelationLevel.GRUDGE),
                        new[] { LookupFilter.HOSTILE },
                        new[] { new LookupFact(LookupFactCategory.HOSTILE, LookupFactCode.Hostile) }),
                    new SocialLookupRow(
                        new HeroRef("hero_guanyu", "Guan Yu"),
                        LookupPartnerStatus.ACTIVE,
                        new SocialLookupScore(new RelationMetrics(Favor: 1200), RelationStage.GOOD_BROTHER, RelationLevel.KINDRED),
                        new[] { LookupFilter.BONDS },
                        new[] { new LookupFact(LookupFactCategory.BOND, LookupFactCode.SwornBond) }),
                }),
        };
        var journalJson = JsonSerializer.Serialize(journal, WireJson.Options);
        var decodedJournal = JsonSerializer.Deserialize<SocialJournal>(journalJson, WireJson.Options)!;
        var decodedLookup = Assert.IsType<SocialLookup>(decodedJournal.Lookup);
        Assert.Equal(RelationLevel.GRUDGE, decodedLookup.Rows[0].Score!.RelationLevel);
        Assert.Equal(LookupFactCode.SwornBond, decodedLookup.Rows[1].Facts[0].Code);
        Assert.Equal(RelationStage.GOOD_BROTHER, decodedLookup.Rows[1].Score!.RelationStage);
        Assert.Equal(RelationLevel.KINDRED, decodedLookup.Rows[1].Score!.RelationLevel);
    }

    [Fact]
    public void RoundTripsNativeSocialWithUnknownCodes()
    {
        var snapshot = new HeroSnapshot
        {
            HeroId = "hero_a",
            Name = "A",
            NativeSocial = new NativeSocialSnapshot(
                PlayerRelationship: new NativePlayerRelationship(
                    NativeRelationStage.Unknown(99),
                    NativeRelationLevel.Unknown(8),
                    new NativePlayerMetrics(-350, 0, 0, 0),
                    -340),
                OutgoingLevels: new Dictionary<string, NativeRelationLevel>
                {
                    ["hero_b"] = NativeRelationLevel.Known(RelationLevel.ANTAGONISTIC),
                    ["hero_c"] = NativeRelationLevel.Known(RelationLevel.UNACQUAINTED),
                    ["hero_d"] = NativeRelationLevel.Unknown(8),
                },
                Bonds: new NativeBondSnapshot(
                    Sworn: new[] { "hero_f" },
                    Romance: new Dictionary<string, BondType> { ["hero_h"] = BondType.BELOVED },
                    Spouse: new[] { "hero_g" }),
                LiveFamily: new NativeFamilySnapshot(Fathers: new[] { "hero_e" })),
        };
        var json = JsonSerializer.Serialize(snapshot, WireJson.Options);
        Assert.Contains("\"stage\":{\"unknownCode\":99}", json);
        Assert.Contains("\"level\":{\"unknownCode\":8}", json);
        Assert.Contains("\"hero_d\":{\"unknownCode\":8}", json);
        Assert.Contains("\"hero_b\":{\"level\":\"ANTAGONISTIC\"}", json);
        Assert.Contains("\"hero_c\":{\"level\":\"UNACQUAINTED\"}", json);
        Assert.Contains("\"fathers\":[\"hero_e\"]", json);
        Assert.DoesNotContain("specialRelations", json);
        Assert.DoesNotContain("mutableBonds", json);

        var decoded = JsonSerializer.Deserialize<HeroSnapshot>(json, WireJson.Options)!;
        var social = decoded.NativeSocial;
        Assert.NotNull(social);
        Assert.Null(social!.PlayerRelationship!.Stage.Stage);
        Assert.Equal(99, social.PlayerRelationship.Stage.UnknownCode);
        Assert.Null(social.PlayerRelationship.Level.Level);
        Assert.Equal(8, social.PlayerRelationship.Level.UnknownCode);
        Assert.Equal(-340, social.PlayerRelationship.Total);
        Assert.Equal(RelationLevel.ANTAGONISTIC, social.OutgoingLevels!["hero_b"].Level);
        Assert.Equal(8, social.OutgoingLevels["hero_d"].UnknownCode);
        Assert.Equal(new[] { "hero_e" }, social.LiveFamily!.Fathers);
        Assert.Equal(new[] { "hero_f" }, social.Bonds!.Sworn);
        Assert.Equal(new[] { "hero_g" }, social.Bonds.Spouse);
        Assert.Equal(BondType.BELOVED, social.Bonds.Romance!["hero_h"]);
    }

    [Fact]
    public void NativeSocialMissingIsUnavailableButEmptyIsAnObservation()
    {
        var legacy = JsonSerializer.Deserialize<HeroSnapshot>(
            """{"heroId":"a","name":"A"}""", WireJson.Options)!;
        Assert.Null(legacy.NativeSocial);
        Assert.DoesNotContain("nativeSocial", JsonSerializer.Serialize(legacy, WireJson.Options));

        var observed = new HeroSnapshot
        {
            HeroId = "a",
            Name = "A",
            NativeSocial = new NativeSocialSnapshot(
                OutgoingLevels: new Dictionary<string, NativeRelationLevel>(),
                Bonds: new NativeBondSnapshot(
                    Sworn: Array.Empty<string>(),
                    Romance: new Dictionary<string, BondType>(),
                    Spouse: Array.Empty<string>())),
        };
        var json = JsonSerializer.Serialize(observed, WireJson.Options);
        Assert.Contains("\"outgoingLevels\":{}", json);
        Assert.Contains("\"sworn\":[]", json);
        Assert.Contains("\"romance\":{}", json);
        Assert.Contains("\"spouse\":[]", json);
        Assert.DoesNotContain("specialRelations", json);
        var decoded = JsonSerializer.Deserialize<HeroSnapshot>(json, WireJson.Options)!;
        Assert.NotNull(decoded.NativeSocial);
        Assert.Empty(decoded.NativeSocial!.OutgoingLevels!);
        Assert.Empty(decoded.NativeSocial.Bonds!.Sworn!);
        Assert.Empty(decoded.NativeSocial.Bonds.Romance!);
        Assert.Empty(decoded.NativeSocial.Bonds.Spouse!);
        Assert.Null(decoded.NativeSocial.Bonds.UnclassifiedRomance);
        Assert.Null(decoded.NativeSocial.PlayerRelationship);

        var unclassified = new NativeBondSnapshot(
            Sworn: new[] { "s1" },
            Romance: new Dictionary<string, BondType> { ["b1"] = BondType.BELOVED },
            Spouse: Array.Empty<string>(),
            UnclassifiedRomance: new[] { "u1", "u2" });
        var uJson = JsonSerializer.Serialize(unclassified, WireJson.Options);
        Assert.Contains("\"unclassifiedRomance\":[\"u1\",\"u2\"]", uJson);
        var uDecoded = JsonSerializer.Deserialize<NativeBondSnapshot>(uJson, WireJson.Options)!;
        Assert.Equal(new[] { "u1", "u2" }, uDecoded.UnclassifiedRomance);
        Assert.Equal(BondType.BELOVED, uDecoded.Romance!["b1"]);

        // R1c: Nonempty UnclassifiedRomance without a complete Romance map is rejected on construction and decode.
        Assert.Throws<ArgumentException>(() => new NativeBondSnapshot(Romance: null, UnclassifiedRomance: new[] { "w" }));
        Assert.Throws<ArgumentException>(() => JsonSerializer.Deserialize<NativeBondSnapshot>(
            """{"romance":null,"unclassifiedRomance":["w"]}""", WireJson.Options));
        Assert.Throws<ArgumentException>(() => JsonSerializer.Deserialize<NativeBondSnapshot>(
            """{"unclassifiedRomance":["w"]}""", WireJson.Options));
        Assert.Throws<ArgumentException>(() => new NativeBondSnapshot(
            Romance: new Dictionary<string, BondType> { ["w"] = BondType.BELOVED },
            UnclassifiedRomance: new[] { "w" }));
        // Empty unclassifiedRomance with null romance remains valid.
        var emptyU = JsonSerializer.Deserialize<NativeBondSnapshot>(
            """{"romance":null,"unclassifiedRomance":[]}""", WireJson.Options)!;
        Assert.Null(emptyU.Romance);
        Assert.Empty(emptyU.UnclassifiedRomance!);
    }

    [Fact]
    public void WrappersRequireExactlyOneRepresentation()
    {
        Assert.Throws<ArgumentException>(() => new NativeRelationLevel());
        Assert.Throws<ArgumentException>(() => new NativeRelationLevel(RelationLevel.FRIEND, 8));
        Assert.Throws<ArgumentException>(() => new NativeRelationStage());
        Assert.Throws<ArgumentException>(() => new NativeRelationStage(RelationStage.NONE, 99));
        Assert.Equal(RelationLevel.FRIEND, NativeRelationLevel.Known(RelationLevel.FRIEND).Level);
        Assert.Equal(8, NativeRelationLevel.Unknown(8).UnknownCode);
        Assert.Equal(RelationStage.BROTHER, NativeRelationStage.Known(RelationStage.BROTHER).Stage);
        Assert.Equal(99, NativeRelationStage.Unknown(99).UnknownCode);
    }

    [Fact]
    public void WrappersRejectInvalidJsonRepresentations()
    {
        Assert.ThrowsAny<Exception>(() => JsonSerializer.Deserialize<NativeRelationLevel>("{}", WireJson.Options));
        Assert.ThrowsAny<Exception>(() => JsonSerializer.Deserialize<NativeRelationLevel>(
            """{"level":"FRIEND","unknownCode":8}""", WireJson.Options));
        Assert.ThrowsAny<Exception>(() => JsonSerializer.Deserialize<NativeRelationStage>("{}", WireJson.Options));
        Assert.ThrowsAny<Exception>(() => JsonSerializer.Deserialize<NativeRelationStage>(
            """{"stage":"NONE","unknownCode":99}""", WireJson.Options));
        // Unknown code zero is a real observation, distinct from missing.
        var zero = JsonSerializer.Deserialize<NativeRelationLevel>(
            """{"unknownCode":0}""", WireJson.Options)!;
        Assert.Null(zero.Level);
        Assert.Equal(0, zero.UnknownCode);
        var known = JsonSerializer.Deserialize<NativeRelationStage>(
            """{"stage":"NONE"}""", WireJson.Options)!;
        Assert.Equal(RelationStage.NONE, known.Stage);
        Assert.Null(known.UnknownCode);
    }

    [Theory]
    [InlineData(8, RelationStage.GOOD_BROTHER, 6, RelationLevel.KINDRED)]
    [InlineData(9, RelationStage.BEST_BROTHER, 7, RelationLevel.LIFEBOUND)]
    public void MapsAdvancedLevelsOnlyForPlayerSwornStages(
        int stageCode, RelationStage stage, int levelCode, RelationLevel expected)
    {
        Assert.Equal(stage, NativeRelationCodes.MapStage(stageCode).Stage);
        Assert.Equal(expected, NativeRelationCodes.MapPlayerLevel(stageCode, levelCode).Level);
        Assert.Equal(levelCode, NativeRelationCodes.MapLevel(levelCode).UnknownCode);
        Assert.Equal(levelCode, NativeRelationCodes.MapPlayerLevel(10, levelCode).UnknownCode);
        Assert.Equal(levelCode, NativeRelationCodes.MapPlayerLevel(14, levelCode).UnknownCode);
    }

    [Fact]
    public void ReadsNamedAndLegacyBetaLevels()
    {
        var sworn = RoundTrip<NativePlayerRelationship[]>("sworn-player-levels.json");
        Assert.Equal(RelationLevel.KINDRED, sworn[0].Level.Level);
        Assert.Equal(6, sworn[1].Level.UnknownCode);
        Assert.Equal(RelationLevel.LIFEBOUND, sworn[2].Level.Level);
        Assert.Equal(7, sworn[3].Level.UnknownCode);
        var levels = RoundTrip<NativeSocialSnapshot>("negative-outgoing-levels.json").OutgoingLevels!;
        for (var i = 1; i <= 6; i++)
            Assert.Equal(NativeRelationCodes.MapLevel(-i), levels[$"target_{i}"]);
        Assert.Equal(-6, levels["legacy"].UnknownCode);
    }

    [Theory]
    [InlineData(-6, RelationLevel.BLOOD_FEUD)]
    [InlineData(-5, RelationLevel.MORTAL_ENEMIES)]
    [InlineData(-4, RelationLevel.BITTER_ENEMIES)]
    [InlineData(-3, RelationLevel.ANTAGONISTIC)]
    [InlineData(-2, RelationLevel.GRUDGE)]
    [InlineData(-1, RelationLevel.AT_ODDS)]
    [InlineData(0, RelationLevel.UNACQUAINTED)]
    [InlineData(1, RelationLevel.ACQUAINTED)]
    [InlineData(2, RelationLevel.FRIEND)]
    [InlineData(3, RelationLevel.GOOD_FRIEND)]
    [InlineData(4, RelationLevel.BEST_FRIEND)]
    [InlineData(5, RelationLevel.BONDED)]
    public void MapsDirectionalLevelCodes(int code, RelationLevel expected)
    {
        Assert.True(NativeRelationCodes.TryMapLevel(code, out var level));
        Assert.Equal(expected, level);
        var wrapper = NativeRelationCodes.MapLevel(code);
        Assert.Equal(expected, wrapper.Level);
        Assert.Null(wrapper.UnknownCode);
        var json = JsonSerializer.Serialize(wrapper, WireJson.Options);
        Assert.Equal($"{{\"level\":\"{expected}\"}}", json);
    }

    [Theory]
    [InlineData(-7)]
    [InlineData(6)]
    [InlineData(99)]
    public void PreservesUnmappedLevelCodes(int code)
    {
        Assert.False(NativeRelationCodes.TryMapLevel(code, out _));
        var wrapper = NativeRelationCodes.MapLevel(code);
        Assert.Null(wrapper.Level);
        Assert.Equal(code, wrapper.UnknownCode);
    }

    [Theory]
    [InlineData(0, RelationStage.NONE)]
    [InlineData(1, RelationStage.FRIEND)]
    [InlineData(2, RelationStage.OPPOSITE_SEX_FRIEND)]
    [InlineData(5, RelationStage.BEST_FRIEND)]
    [InlineData(6, RelationStage.OPPOSITE_SEX_BEST_FRIEND)]
    [InlineData(7, RelationStage.BROTHER)]
    [InlineData(9, RelationStage.BEST_BROTHER)]
    [InlineData(10, RelationStage.GIRLFRIEND)]
    [InlineData(13, RelationStage.LOVE_UNTIL_DEATH)]
    [InlineData(14, RelationStage.LOVER)]
    [InlineData(17, RelationStage.SAME_BLOOD_BEST)]
    public void MapsNativeStageCodes(int code, RelationStage expected)
    {
        var wrapper = NativeRelationCodes.MapStage(code);
        Assert.Equal(expected, wrapper.Stage);
        Assert.Null(wrapper.UnknownCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(18)]
    [InlineData(99)]
    public void PreservesUnmappedStageCodes(int code)
    {
        var wrapper = NativeRelationCodes.MapStage(code);
        Assert.Null(wrapper.Stage);
        Assert.Equal(code, wrapper.UnknownCode);
    }

    [Fact]
    public void RoundTripsOrganizationReplayFixture()
    {
        var batch = RoundTrip<EventBatch>("organization-replay.json");
        Assert.Equal(3, batch.Events.Count);
        var day100 = Assert.IsType<DayTick>(batch.Events[0]);
        Assert.NotNull(day100.ScenarioClans);
        Assert.Equal("head-H", day100.LiveClans!["GI1001"].HeadHeroId);
        Assert.Equal(new[] { "borrowed-B" }, day100.PlayerHousehold!.BorrowedRetainerHeroIds);
        var day101 = Assert.IsType<DayTick>(batch.Events[1]);
        Assert.Null(day101.LiveClans);
        Assert.Null(day101.PlayerHousehold!.RetainerHeroIds);
        var day102 = Assert.IsType<DayTick>(batch.Events[2]);
        Assert.Empty(day102.PlayerHousehold!.BorrowedRetainerHeroIds!);
    }

    [Fact]
    public void RoundTripsProposalEligibilityAndRevokeRelationFixtures()
    {
        var batch = RoundTrip<EventBatch>("proposal-eligibility-replay.json");
        var tick = Assert.IsType<DayTick>(Assert.Single(batch.Events));
        Assert.Equal("vanilla-example", tick.ScenarioProfile!.ProfileId);
        Assert.Equal(5, tick.ScenarioProfile.AnchorFamilies!.Count);
        Assert.Equal(new[] { "anchor-S" }, tick.ScenarioProfile.AnchorFamilies["anchor-D"].Fathers);

        var commands = RoundTrip<CommandBatch>("revoke-relation-command.json");
        Assert.Collection(
            commands.Commands,
            c =>
            {
                var direct = Assert.IsType<RevokeRelation>(c);
                Assert.Equal(BondType.SWORN_BOND, direct.Relation);
                Assert.Null(direct.RestoredLevelAToB);
                Assert.Null(direct.RestoredLevelBToA);
            },
            c =>
            {
                var extended = Assert.IsType<RevokeRelation>(c);
                Assert.Equal(BondType.BELOVED, extended.Relation);
                Assert.Equal("capture-42", tick.RepairSnapshotId);
                Assert.Equal(tick.RepairSnapshotId, extended.RepairSnapshotId);
                Assert.Equal(RelationLevel.BEST_FRIEND, extended.RestoredLevelAToB);
                Assert.Equal(RelationLevel.GOOD_FRIEND, extended.RestoredLevelBToA);
            });

        Assert.Equal(new[] { "anchor-D" }, tick.Heroes[0].NativeSocial!.Bonds!.Sworn);
        var ack = RoundTrip<CommandAck>("bond-repair-ack.json");
        Assert.Equal(2, ack.RepairResults!.Count);
        Assert.Equal(BondRepairStatus.APPLIED, ack.RepairResults[0].Status);
        Assert.Equal(RelationLevel.BEST_FRIEND, ack.RepairResults[1].RestoredLevelAToB);
        Assert.Equal(RelationLevel.GOOD_FRIEND, ack.RepairResults[1].RestoredLevelBToA);
    }

    [Fact]
    public void RoundTripsNativeBondSlotsFixtureWithZeroAndPartialStates()
    {
        var samples = RoundTrip<NativeSocialSnapshot[]>("native-bond-slots.json");
        Assert.Equal(7, samples.Length);
        Assert.Equal(RelationLevel.UNACQUAINTED, samples[0].OutgoingLevels!["hero_zero"].Level);
        Assert.Equal(new[] { "hero_sworn" }, samples[0].Bonds!.Sworn);
        Assert.Equal(BondType.BELOVED, samples[0].Bonds!.Romance!["hero_beloved"]);
        Assert.Equal(BondType.LOVER, samples[0].Bonds!.Romance!["hero_lover"]);
        Assert.Equal(new[] { "hero_spouse" }, samples[0].Bonds!.Spouse);
        Assert.Null(samples[0].Bonds!.UnclassifiedRomance);
        Assert.Null(samples[1].Bonds!.Sworn);
        Assert.Empty(samples[1].Bonds!.Spouse!);
        Assert.Null(samples[2].Bonds!.Romance);
        Assert.Null(samples[3].Bonds!.Spouse);
        Assert.Empty(samples[4].Bonds!.Sworn!);
        Assert.Empty(samples[4].Bonds!.Romance!);
        Assert.Empty(samples[4].Bonds!.Spouse!);
        Assert.Equal(BondType.BELOVED, samples[5].Bonds!.Romance!["hero_beloved"]);
        Assert.Equal(new[] { "hero_unknown_romance" }, samples[5].Bonds!.UnclassifiedRomance);
        Assert.Empty(samples[6].Bonds!.Romance!);
        Assert.Equal(new[] { "hero_npc_romance" }, samples[6].Bonds!.UnclassifiedRomance);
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
