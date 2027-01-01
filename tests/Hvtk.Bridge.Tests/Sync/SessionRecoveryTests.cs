using Hvtk.Bridge.Sidecar;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class SessionRecoveryTests
{
    private static readonly CampaignRef Campaign = new("a", "scenario", "A", 155);
    private static readonly HeroRef Player = new("a", "A");
    private static readonly GameDate Date = new(190, 3, 15);

    [Fact]
    public async Task StaleEpochAfterConnectionIsRenewedInsteadOfRetriedForever()
    {
        var handler = new RecoveryHandler();
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        await handler.FirstPoll.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var firstEpoch = handler.SyncRequests[0].SessionEpoch!.Value;
        var takeoverEpoch = firstEpoch + 10_000;
        handler.SimulateTakeover(takeoverEpoch);

        await WaitUntil(() => connection.State == BridgeConnectionState.Connected && handler.SyncRequests.Count >= 2);
        var renewedEpoch = handler.SyncRequests[^1].SessionEpoch!.Value;
        Assert.True(renewedEpoch > takeoverEpoch);

        var obsoleteBefore = handler.ObsoleteEpochRequests;
        await WaitUntil(() => handler.PollsWithEpoch(renewedEpoch) >= 2);
        Assert.Equal(obsoleteBefore, handler.ObsoleteEpochRequests);
        Assert.Equal(0, handler.Rewinds);
    }

    [Fact]
    public async Task LaterDayReconnectResyncsWithLatestObservedDateWithoutRewind()
    {
        var handler = new RecoveryHandler();
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        await handler.FirstPoll.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var laterDate = new GameDate(190, 4, 2);
        session.ObserveDate(laterDate);
        handler.ForceSessionRequiredOnce = true;

        await WaitUntil(() => handler.SyncRequests.Count >= 2);
        Assert.Equal(laterDate, handler.SyncRequests[1].CurrentDate);
        Assert.Null(handler.RewoundFromDays[1]);
        Assert.Equal(0, handler.Rewinds);
    }

    [Fact]
    public async Task EnqueuedDayTickAdvancesTheDateUsedForFreshSync()
    {
        var handler = new RecoveryHandler();
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        await handler.FirstPoll.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var laterDate = new GameDate(190, 4, 2);
        Assert.True(session.Enqueue(new DayTick(laterDate, Array.Empty<HeroSnapshot>())));
        handler.ForceSessionRequiredOnce = true;

        await WaitUntil(() => handler.SyncRequests.Count >= 2);
        Assert.Equal(laterDate, handler.SyncRequests[1].CurrentDate);
        Assert.Equal(0, handler.Rewinds);
    }

    [Fact]
    public async Task InitialSyncUsesLatestObservedDateWhenReadinessIsDelayed()
    {
        var allowReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var readyEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new RecoveryHandler
        {
            OnReady = async (_, ct) =>
            {
                readyEntered.TrySetResult();
                await allowReady.Task.WaitAsync(ct);
                return Json(new ServerIdentity("hero-ai-server", "test", WireProtocol.Version, "ready"));
            },
        };

        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var session = connection.EnterWorld(Campaign, Date, Player);
        await readyEntered.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var laterDate = new GameDate(190, 5, 10);
        session.ObserveDate(laterDate);
        allowReady.SetResult();

        await WaitUntil(() => handler.SyncRequests.Count >= 1);
        Assert.Equal(laterDate, handler.SyncRequests[0].CurrentDate);
        Assert.Equal(0, handler.Rewinds);
    }

    [Fact]
    public async Task SwitchingWorldsDuringBackoffCancelsOldWorldRecovery()
    {
        var handler = new RecoveryHandler { ForceSessionRequiredOnce = true };
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        var campaignA = Campaign with { PlayerId = "a" };
        var campaignB = Campaign with { PlayerId = "b", PlayerName = "B" };
        var laterDate = new GameDate(190, 6, 1);

        connection.EnterWorld(campaignA, Date, Player);
        await handler.BackoffStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(50);

        handler.MarkWorldSwitch(campaignA.PlayerId);
        connection.EnterWorld(campaignB, laterDate, new HeroRef("b", "B"));

        await WaitUntil(() => handler.HasSyncedPlayer("b"));
        await WaitUntil(() => connection.State == BridgeConnectionState.Connected);
        await Task.Delay(350);
        Assert.Equal(0, handler.OldWorldSyncsAfterSwitch);
        Assert.Contains(handler.SyncRequests, sync => sync.Campaign.PlayerId == "b" && sync.CurrentDate == laterDate);
    }

    [Fact]
    public async Task LeavingWorldDuringBackoffCancelsOldWorldRecovery()
    {
        var handler = new RecoveryHandler { ForceSessionRequiredOnce = true };
        using var connection = new BridgeConnection(18420, _ => { }, handler);
        connection.EnterWorld(Campaign, Date, Player);
        await handler.BackoffStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(50);

        handler.MarkWorldSwitch(Campaign.PlayerId);
        connection.LeaveWorld();

        await Task.Delay(350);
        Assert.Equal(0, handler.OldWorldSyncsAfterSwitch);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
            await Task.Delay(20, timeout.Token);
    }

    private static HttpResponseMessage Json<T>(T value) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(value, options: WireJson.Options) };

    private static HttpResponseMessage Conflict(string code, long? currentEpoch = null)
    {
        var body = new Dictionary<string, object?> { ["error"] = code };
        if (currentEpoch.HasValue)
            body["currentEpoch"] = currentEpoch.Value;
        return new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = JsonContent.Create(body),
        };
    }

    private sealed class RecoveryHandler : HttpMessageHandler
    {
        private readonly object gate = new();
        private readonly List<SessionSyncRequest> syncs = new();
        private readonly List<int?> rewoundFromDays = new();
        private readonly Dictionary<long, int> pollEpochs = new();
        private int lastSeenDay = -1;
        private long activeEpoch;
        private int obsoleteEpochRequests;
        private int oldWorldSyncsAfterSwitch;
        private bool switched;
        private string? oldPlayerId;

        public Func<int, CancellationToken, Task<HttpResponseMessage>>? OnReady { get; set; }
        public bool ForceSessionRequiredOnce { get; set; }
        public TaskCompletionSource FirstPoll { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource BackoffStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IReadOnlyList<SessionSyncRequest> SyncRequests { get { lock (gate) return syncs.ToArray(); } }
        public IReadOnlyList<int?> RewoundFromDays { get { lock (gate) return rewoundFromDays.ToArray(); } }
        public int Rewinds { get { lock (gate) return rewoundFromDays.Count(day => day != null); } }
        public int ObsoleteEpochRequests { get { lock (gate) return obsoleteEpochRequests; } }
        public int OldWorldSyncsAfterSwitch { get { lock (gate) return oldWorldSyncsAfterSwitch; } }

        public int PollsWithEpoch(long epoch) { lock (gate) return pollEpochs.GetValueOrDefault(epoch); }

        public bool HasSyncedPlayer(string playerId) { lock (gate) return syncs.Any(s => s.Campaign.PlayerId == playerId); }

        public void SimulateTakeover(long epoch)
        {
            lock (gate)
                activeEpoch = epoch;
        }

        public void MarkWorldSwitch(string playerId)
        {
            lock (gate)
            {
                switched = true;
                oldPlayerId = playerId;
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/ready":
                    return OnReady != null
                        ? await OnReady(1, ct).ConfigureAwait(false)
                        : Json(new ServerIdentity("hero-ai-server", "test", WireProtocol.Version, "ready"));
                case "/api/v1/session/sync":
                    var sync = await request.Content!.ReadFromJsonAsync<SessionSyncRequest>(WireJson.Options, ct).ConfigureAwait(false);
                    return HandleSync(sync!);
                case "/api/v1/events/batch":
                    var batch = await request.Content!.ReadFromJsonAsync<EventBatch>(WireJson.Options, ct).ConfigureAwait(false);
                    return HandleEvents(batch!);
                case "/api/v1/commands":
                    return HandlePoll(request.RequestUri.Query);
                case "/api/v1/commands/ack":
                    var ack = await request.Content!.ReadFromJsonAsync<CommandAck>(WireJson.Options, ct).ConfigureAwait(false);
                    return HandleEpochCheck(ack!.SessionEpoch);
                case "/api/v1/social/settings":
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                default:
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
            }
        }

        private HttpResponseMessage HandleSync(SessionSyncRequest sync)
        {
            lock (gate)
            {
                if (switched && sync.Campaign.PlayerId == oldPlayerId)
                    oldWorldSyncsAfterSwitch++;
                var epoch = sync.SessionEpoch;
                if (epoch == null || epoch <= activeEpoch)
                {
                    obsoleteEpochRequests++;
                    return Conflict("stale_session", activeEpoch);
                }
                var previousDay = lastSeenDay;
                var rewind = previousDay >= 0 && sync.CurrentDate.GameDay < previousDay;
                if (rewind)
                    lastSeenDay = -1;
                lastSeenDay = Math.Max(lastSeenDay, sync.CurrentDate.GameDay);
                activeEpoch = epoch.Value;
                syncs.Add(sync);
                rewoundFromDays.Add(rewind ? previousDay : null);
                return Json(new SessionSyncResponse("key", "test", rewind ? previousDay : null, activeEpoch));
            }
        }

        private HttpResponseMessage HandleEvents(EventBatch batch)
        {
            lock (gate)
            {
                if (batch.SessionEpoch != activeEpoch)
                {
                    obsoleteEpochRequests++;
                    return Conflict("stale_session", activeEpoch);
                }
                foreach (var tick in batch.Events.OfType<DayTick>())
                    lastSeenDay = Math.Max(lastSeenDay, tick.Date.GameDay);
                return Json(new EventAck(batch.Events.Count, 0));
            }
        }

        private HttpResponseMessage HandlePoll(string query)
        {
            long? epoch = null;
            foreach (var part in query.TrimStart('?').Split('&'))
            {
                if (part.StartsWith("sessionEpoch=", StringComparison.Ordinal))
                    epoch = long.Parse(part["sessionEpoch=".Length..]);
            }
            lock (gate)
            {
                if (ForceSessionRequiredOnce)
                {
                    ForceSessionRequiredOnce = false;
                    BackoffStarted.TrySetResult();
                    return Conflict("session_required");
                }
                if (epoch != activeEpoch)
                {
                    obsoleteEpochRequests++;
                    return Conflict("stale_session", activeEpoch);
                }
                pollEpochs[epoch.Value] = pollEpochs.GetValueOrDefault(epoch.Value) + 1;
                FirstPoll.TrySetResult();
                return Json(new CommandBatch("key", Array.Empty<ServerCommand>()));
            }
        }

        private HttpResponseMessage HandleEpochCheck(long? epoch)
        {
            lock (gate)
            {
                if (epoch != activeEpoch)
                {
                    obsoleteEpochRequests++;
                    return Conflict("stale_session", activeEpoch);
                }
                return Json(new { acked = 0 });
            }
        }
    }
}
