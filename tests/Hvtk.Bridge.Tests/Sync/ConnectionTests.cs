using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Sidecar;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class ConnectionTests
{
    private static readonly CampaignRef Campaign = new("a", "scenario", "A", 155);
    private static readonly HeroRef Player = new("a", "A");
    private static readonly GameDate Date = new(190, 3, 15);

    [Fact]
    public void OverflowDropsAnUnsentDaySnapshotAndReservesAChoice()
    {
        var session = new WorldSession(new SessionSyncRequest(Campaign, Date, Player, 1));
        var first = new DayTick(Date, Array.Empty<HeroSnapshot>());
        Assert.True(session.Enqueue(first));
        for (var i = 0; i < 31; i++)
            Assert.True(session.Enqueue(new BattleEnded(Date, null, $"Battle {i}", null, new[] { new BattleSide(null, true, new[] { "a", "b" }) })));
        Assert.False(session.Enqueue(new DayTick(Date with { Day = 16 }, Array.Empty<HeroSnapshot>())));
        Assert.True(session.Enqueue(new PlayerDecision("choice", 0)));
        var events = session.DrainEvents();
        Assert.Equal(32, events.Length);
        Assert.DoesNotContain(first, events);
        Assert.IsType<PlayerDecision>(events[^1]);
    }

    [Fact]
    public async Task LostEventAndAckResponsesAreRetriedWithUnchangedBodies()
    {
        var handler = new RetryHandler();
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        Assert.True(session.Enqueue(new DayTick(Date, Array.Empty<HeroSnapshot>())));
        await handler.EventRetried.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var command = await WaitForCommand(session);
        session.AppliedCommand(command.CommandId, Date.GameDay);
        Assert.Empty(session.PendingCommands());
        await handler.AckRetried.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Empty(session.PendingCommands());
        await WaitUntil(() => connection.State == BridgeConnectionState.Connected);
    }

    [Fact]
    public async Task IncompatibleReadinessBlocksSyncAndReportsIncompatibleState()
    {
        var handler = new ReadinessGateHandler(
            _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ServerIdentity("hero-ai-server", "0.2.0", WireProtocol.Version - 1, "ready"), options: WireJson.Options),
            });
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        connection.EnterWorld(Campaign, Date, Player);

        await handler.Probed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await WaitUntil(() => connection.State == BridgeConnectionState.Incompatible);
        Assert.Equal(0, handler.SyncCount);
    }

    [Fact]
    public async Task BridgeRetriesReadinessIndependentlyBeforeSyncing()
    {
        var attempts = 0;
        var handler = new ReadinessGateHandler(_ =>
        {
            if (Interlocked.Increment(ref attempts) < 3)
                throw new HttpRequestException("Sidecar starting");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ServerIdentity("hero-ai-server", "0.2.0", WireProtocol.Version, "ready"), options: WireJson.Options),
            };
        });
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        connection.EnterWorld(Campaign, Date, Player);

        await handler.Synced.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await WaitUntil(() => connection.State == BridgeConnectionState.Connected);
        Assert.True(attempts >= 3);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
            await Task.Delay(20, timeout.Token);
    }

    private static async Task<ServerCommand> WaitForCommand(WorldSession session)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            if (session.PendingCommands().FirstOrDefault() is { } command)
                return command;
            await Task.Delay(20, timeout.Token);
        }
    }

    private sealed class RetryHandler : HttpMessageHandler
    {
        private string? eventBody;
        private string? ackBody;
        private bool acknowledged;
        public TaskCompletionSource EventRetried { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource AckRetried { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/ready":
                    return Json(new ServerIdentity("hero-ai-server", "test", WireProtocol.Version, "ready"));
                case "/api/v1/session/sync":
                    var sync = await request.Content!.ReadFromJsonAsync<SessionSyncRequest>(WireJson.Options, ct);
                    return Json(new SessionSyncResponse("key", "test", SessionEpoch: sync!.SessionEpoch));
                case "/api/v1/events/batch":
                    var batch = await request.Content!.ReadAsStringAsync(ct);
                    if (eventBody == null)
                    {
                        eventBody = batch;
                        throw new HttpRequestException("Event response lost");
                    }
                    Assert.Equal(eventBody, batch);
                    EventRetried.TrySetResult();
                    return Json(new EventAck(1, 1));
                case "/api/v1/commands/ack":
                    var ack = await request.Content!.ReadAsStringAsync(ct);
                    if (ackBody == null)
                    {
                        ackBody = ack;
                        acknowledged = true;
                        throw new HttpRequestException("ACK response lost");
                    }
                    Assert.Equal(ackBody, ack);
                    AckRetried.TrySetResult();
                    return Json(new { acked = 0 });
                case "/api/v1/commands":
                    var commands = acknowledged
                        ? Array.Empty<ServerCommand>()
                        : new ServerCommand[] { new AdjustRelationMetrics("cmd", new HeroPair("a", "b")) };
                    return Json(new CommandBatch("key", commands));
                default:
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
            }
        }

        private static HttpResponseMessage Json<T>(T value) =>
            new(HttpStatusCode.OK) { Content = JsonContent.Create(value, options: WireJson.Options) };
    }

    private sealed class ReadinessGateHandler : HttpMessageHandler
    {
        private readonly Func<int, HttpResponseMessage> onReady;
        public Func<int, HttpStatusCode>? OnSettings { get; init; }
        public bool DisconnectOnce { get; init; }
        public int SettingsCount;
        public int EventCount;
        public int SuccessfulSettings;
        public int SettingsBeforeEvent;
        public int PollCount;
        private int readyCount;
        private int syncCount;

        public ReadinessGateHandler(Func<int, HttpResponseMessage> onReady) => this.onReady = onReady;

        public int SyncCount => Volatile.Read(ref syncCount);
        public TaskCompletionSource Probed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Synced { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/ready":
                    var count = Interlocked.Increment(ref readyCount);
                    try
                    {
                        return onReady(count);
                    }
                    finally
                    {
                        Probed.TrySetResult();
                    }
                case "/api/v1/session/sync":
                    Interlocked.Increment(ref syncCount);
                    var sync = await request.Content!.ReadFromJsonAsync<SessionSyncRequest>(WireJson.Options, ct);
                    Synced.TrySetResult();
                    return Json(new SessionSyncResponse("key", "test", SessionEpoch: sync!.SessionEpoch));
                case "/api/v1/events/batch":
                    SettingsBeforeEvent = SuccessfulSettings;
                    Interlocked.Increment(ref EventCount);
                    return Json(new EventAck(1, 0));
                case "/api/v1/commands":
                    if (Interlocked.Increment(ref PollCount) == 1 && DisconnectOnce)
                        throw new HttpRequestException("Restarted sidecar");
                    return Json(new CommandBatch("key", Array.Empty<ServerCommand>()));
                case "/api/v1/social/settings":
                    if (request.Method != HttpMethod.Put)
                        return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
                    LastSettingsBody = await request.Content!.ReadAsStringAsync(ct);
                    var attempt = Interlocked.Increment(ref SettingsCount);
                    var status = OnSettings?.Invoke(attempt) ?? HttpStatusCode.OK;
                    if (status != HttpStatusCode.OK)
                        return new HttpResponseMessage(status);
                    Interlocked.Increment(ref SuccessfulSettings);
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(LastSettingsBody, System.Text.Encoding.UTF8, "application/json"),
                    };
                case "/api/v1/social/crushes":
                    if (request.Method == HttpMethod.Get)
                        return Json(new PlayerCrushes(Crushes.ToArray()));
                    if (request.Method == HttpMethod.Put)
                    {
                        var body = await request.Content!.ReadFromJsonAsync<SetPlayerCrushRequest>(WireJson.Options, ct);
                        LastCrushBody = JsonSerializer.Serialize(body, WireJson.Options);
                        if (body!.IsCrush) Crushes.Add(body.HeroId);
                        else Crushes.Remove(body.HeroId);
                        return Json(new PlayerCrushStatus(body.HeroId, body.IsCrush, Crushes.ToArray()));
                    }
                    return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
                default:
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
            }
        }

        public string? LastSettingsBody { get; private set; }
        public string? LastCrushBody { get; private set; }
        public HashSet<string> Crushes { get; } = new(StringComparer.Ordinal);

        private static HttpResponseMessage Json<T>(T value) =>
            new(HttpStatusCode.OK) { Content = JsonContent.Create(value, options: WireJson.Options) };
    }

    private static HttpResponseMessage Ready(int _) => new(HttpStatusCode.OK)
    {
        Content = JsonContent.Create(new ServerIdentity("hero-ai-server", "test", WireProtocol.Version, "ready"), options: WireJson.Options),
    };

    [Fact]
    public async Task FirstTickWaitsForSettingsAndRetriesTransientFailure()
    {
        var handler = new ReadinessGateHandler(Ready)
        {
            OnSettings = attempt => attempt == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK,
        };
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        Assert.True(session.Enqueue(new DayTick(Date, Array.Empty<HeroSnapshot>())));
        await WaitUntil(() => Volatile.Read(ref handler.EventCount) == 1);
        Assert.True(handler.SettingsBeforeEvent > 0);
        Assert.True(handler.SettingsCount >= 2);
    }

    [Fact]
    public async Task MissingSettingsRouteDoesNotBlockEventsOrRetryEachPoll()
    {
        var handler = new ReadinessGateHandler(Ready) { OnSettings = _ => HttpStatusCode.NotFound };
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        Assert.True(session.Enqueue(new DayTick(Date, Array.Empty<HeroSnapshot>())));
        await WaitUntil(() => Volatile.Read(ref handler.PollCount) >= 2);
        Assert.Equal(1, handler.EventCount);
        Assert.Equal(1, handler.SettingsCount);
        Assert.Equal(1, handler.SyncCount);
    }

    [Fact]
    public async Task ReconnectRestoresSettingsInTheSameWorld()
    {
        var handler = new ReadinessGateHandler(Ready) { DisconnectOnce = true };
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        connection.EnterWorld(Campaign, Date, Player);
        await WaitUntil(() => Volatile.Read(ref handler.PollCount) >= 2);
        Assert.Equal(2, handler.SuccessfulSettings);
    }

    [Fact]
    public async Task TickRefreshesSettingsEvenWhenRestartWasNotObserved()
    {
        var handler = new ReadinessGateHandler(Ready);
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        connection.SetSocialSettings(new SocialSettings(SocialIntervalDays: 3));
        var session = connection.EnterWorld(Campaign, Date, Player);
        await WaitUntil(() => Volatile.Read(ref handler.PollCount) == 1);
        Assert.True(session.Enqueue(new DayTick(Date, Array.Empty<HeroSnapshot>())));
        await WaitUntil(() => Volatile.Read(ref handler.EventCount) == 1);
        Assert.Equal(2, handler.SettingsBeforeEvent);
        Assert.Contains("\"socialIntervalDays\":3", handler.LastSettingsBody);
    }

    [Fact]
    public async Task LiveSettingsUsePutAndPreserveZeroDecay()
    {
        var handler = new ReadinessGateHandler(Ready);
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        connection.EnterWorld(Campaign, Date, Player);
        await WaitUntil(() => Volatile.Read(ref handler.SuccessfulSettings) == 1);
        connection.SetSocialSettings(new SocialSettings(18, 5, 5, 20, 0, "HIGH"));
        await WaitUntil(() => Volatile.Read(ref handler.SuccessfulSettings) == 2);
        using var body = JsonDocument.Parse(handler.LastSettingsBody!);
        Assert.Equal(18, body.RootElement.GetProperty("interactionsPerHeroPerYear").GetInt32());
        Assert.Equal(0, body.RootElement.GetProperty("annualDecayRatePercent").GetInt32());
        Assert.Equal("HIGH", body.RootElement.GetProperty("conflictLevel").GetString());
    }

    [Fact]
    public async Task ReadAndSetCrushesUseSessionScopedEndpoints()
    {
        var handler = new ReadinessGateHandler(Ready);
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        await WaitUntil(() => Volatile.Read(ref handler.PollCount) >= 1);

        var initial = await connection.ReadCrushes(session, CancellationToken.None);
        Assert.Empty(initial.CrushHeroIds);

        var marked = await connection.SetCrush(session, "hero_diaochan", true, CancellationToken.None);
        Assert.Equal("hero_diaochan", marked.HeroId);
        Assert.True(marked.IsCrush);
        Assert.Equal(new[] { "hero_diaochan" }, marked.CrushHeroIds);

        var listed = await connection.ReadCrushes(session, CancellationToken.None);
        Assert.Equal(new[] { "hero_diaochan" }, listed.CrushHeroIds);

        var unmarked = await connection.SetCrush(session, "hero_diaochan", false, CancellationToken.None);
        Assert.False(unmarked.IsCrush);
        Assert.Empty(unmarked.CrushHeroIds);
    }

    [Theory]
    [InlineData(2, "bad-2")]
    [InlineData(0, "bad-0")]
    [InlineData(99, "bad-99")]
    public async Task RejectsPolledCommandBatchWithUnsupportedSchemaVersion(int badSchema, string commandId)
    {
        var logs = new System.Collections.Concurrent.ConcurrentBag<string>();
        var handler = new ControlledPollHandler(
            () => $$"""{"schemaVersion":{{badSchema}},"campaignKey":"camp-key","commands":[{"type":"set_relation","commandId":"{{commandId}}","pair":{"heroA":"a","heroB":"b"},"relation":"SWORN_BOND"}]}""");
        using var connection = new BridgeConnection(18420, logs.Add, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);

        await handler.WaitForPoll(1);
        await WaitUntil(() => logs.Any(l => l.Contains("schemaVersion", StringComparison.OrdinalIgnoreCase)) || session.PendingCommands().Any());

        Assert.DoesNotContain(session.PendingCommands(), c => c.CommandId == commandId);
        Assert.DoesNotContain(commandId, handler.AckedIds);
        Assert.Contains(logs, l => l.Contains("schemaVersion", StringComparison.OrdinalIgnoreCase) && l.Contains(badSchema.ToString()));
    }

    [Theory]
    [InlineData(true, "ok-1")]
    [InlineData(false, "ok-default")]
    public async Task AcceptsValidAndDefaultSchemaCommandBatches(bool includeSchema, string commandId)
    {
        var schemaField = includeSchema ? "\"schemaVersion\":1," : "";
        var handler = new ControlledPollHandler(
            () => $$"""{{{schemaField}}"campaignKey":"camp-key","commands":[{"type":"set_relation","commandId":"{{commandId}}","pair":{"heroA":"a","heroB":"b"},"relation":"SWORN_BOND"}]}""");
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);

        await handler.WaitForPoll(1);
        await WaitUntil(() => session.PendingCommands().Any(c => c.CommandId == commandId));
        session.AppliedCommand(commandId, Date.GameDay);
        await WaitUntil(() => handler.AckedIds.Contains(commandId));
    }

    [Fact]
    public async Task RejectsWrongCampaignBatchThenRecovers()
    {
        var responses = new Queue<string>(new[]
        {
            """{"schemaVersion":1,"campaignKey":"wrong-camp","commands":[{"type":"set_relation","commandId":"bad-camp","pair":{"heroA":"a","heroB":"b"},"relation":"SWORN_BOND"}]}""",
            """{"schemaVersion":1,"campaignKey":"camp-key","commands":[{"type":"set_relation","commandId":"good-camp","pair":{"heroA":"a","heroB":"b"},"relation":"SWORN_BOND"}]}""",
        });
        var handler = new ControlledPollHandler(() => responses.Count > 1 ? responses.Dequeue() : responses.Peek());
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);

        await handler.WaitForPoll(1);
        Assert.DoesNotContain(session.PendingCommands(), c => c.CommandId == "bad-camp");
        await WaitUntil(() => session.PendingCommands().Any(c => c.CommandId == "good-camp"));
        Assert.DoesNotContain(session.PendingCommands(), c => c.CommandId == "bad-camp");
        Assert.DoesNotContain("bad-camp", handler.AckedIds);
    }

    [Fact]
    public async Task RecoversAfterInvalidSchemaPollWithoutApplyingBadCommand()
    {
        var responses = new Queue<string>(new[]
        {
            """{"schemaVersion":2,"campaignKey":"camp-key","commands":[{"type":"set_relation","commandId":"bad-schema","pair":{"heroA":"a","heroB":"b"},"relation":"SWORN_BOND"}]}""",
            """{"schemaVersion":1,"campaignKey":"camp-key","commands":[{"type":"set_relation","commandId":"good-next","pair":{"heroA":"a","heroB":"b"},"relation":"SWORN_BOND"}]}""",
        });
        var handler = new ControlledPollHandler(() => responses.Count > 1 ? responses.Dequeue() : responses.Peek());
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);

        await handler.WaitForPoll(1);
        Assert.DoesNotContain(session.PendingCommands(), c => c.CommandId == "bad-schema");
        await WaitUntil(() => session.PendingCommands().Any(c => c.CommandId == "good-next"));
        Assert.DoesNotContain(session.PendingCommands(), c => c.CommandId == "bad-schema");
        Assert.DoesNotContain("bad-schema", handler.AckedIds);
    }

    private sealed class ControlledPollHandler : HttpMessageHandler
    {
        private readonly Func<string> nextPollJson;
        private readonly object gate = new();
        private readonly List<TaskCompletionSource> pollWaiters = new();
        public int PollCount;
        public System.Collections.Concurrent.ConcurrentBag<string> AckedIds { get; } = new();

        public ControlledPollHandler(Func<string> nextPollJson) => this.nextPollJson = nextPollJson;

        public Task WaitForPoll(int targetCount)
        {
            lock (gate)
            {
                if (PollCount >= targetCount) return Task.CompletedTask;
                while (pollWaiters.Count < targetCount)
                    pollWaiters.Add(new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
                return pollWaiters[targetCount - 1].Task.WaitAsync(TimeSpan.FromSeconds(10));
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            switch (path)
            {
                case "/ready":
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new ServerIdentity("hero-ai-server", "test", WireProtocol.Version, "ready"), options: WireJson.Options),
                    };
                case "/api/v1/session/sync":
                    var sync = await request.Content!.ReadFromJsonAsync<SessionSyncRequest>(WireJson.Options, ct);
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new SessionSyncResponse("camp-key", "test", SessionEpoch: sync?.SessionEpoch), options: WireJson.Options),
                    };
                case "/api/v1/social/settings":
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new SocialSettings(), options: WireJson.Options),
                    };
                case "/api/v1/commands":
                    string json;
                    int count;
                    lock (gate)
                    {
                        json = nextPollJson();
                        count = ++PollCount;
                        for (var i = 0; i < Math.Min(count, pollWaiters.Count); i++)
                            pollWaiters[i].TrySetResult();
                    }
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
                    };
                case "/api/v1/commands/ack":
                    var ack = await request.Content!.ReadFromJsonAsync<CommandAck>(WireJson.Options, ct);
                    if (ack != null)
                    {
                        foreach (var id in ack.CommandIds)
                            AckedIds.Add(id);
                    }
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
                    };
                default:
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
                    };
            }
        }
    }
}
