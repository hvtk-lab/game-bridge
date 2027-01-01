using Hvtk.Bridge.Sidecar;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class BridgeHttpClientTests
{
    private static readonly CampaignRef Campaign = new("a", "scenario", "A", 155);
    private static readonly HeroRef Player = new("a", "A");
    private static readonly GameDate Date = new(190, 3, 15);

    [Fact]
    public void DefaultTimeoutsSplitFastAndHeavyAndDisableHttpClientTimeout()
    {
        using var client = new BridgeHttpClient(18420, new FakeHandler(_ => Task.FromResult(Ok(new { }))));

        Assert.Equal(TimeSpan.FromSeconds(4), BridgeHttpClient.DefaultFastTimeout);
        Assert.Equal(TimeSpan.FromSeconds(15), BridgeHttpClient.DefaultHeavyTimeout);
        Assert.Equal(TimeSpan.FromSeconds(4), client.FastTimeout);
        Assert.Equal(TimeSpan.FromSeconds(15), client.HeavyTimeout);
        Assert.Equal(Timeout.InfiniteTimeSpan, client.ClientTimeout);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BridgeHttpClient(18420, new FakeHandler(_ => Task.FromResult(Ok(new { }))), fastTimeout: TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BridgeHttpClient(18420, new FakeHandler(_ => Task.FromResult(Ok(new { }))), heavyTimeout: TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public async Task FastEndpointsTimeoutWhileHeavyEndpointsWaitForHeavyTimeout()
    {
        var handler = new FakeHandler(async (request, ct) =>
        {
            if (request.RequestUri!.AbsolutePath is "/api/v1/session/sync" or "/api/v1/events/batch")
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100), ct);
                return request.RequestUri.AbsolutePath == "/api/v1/session/sync"
                    ? Ok(new SessionSyncResponse("key", "test", SessionEpoch: 1))
                    : Ok(new EventAck(1, 0));
            }

            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var client = new BridgeHttpClient(
            18420,
            handler,
            fastTimeout: TimeSpan.FromMilliseconds(30),
            heavyTimeout: TimeSpan.FromSeconds(5));

        var probe = await client.ProbeReady(CancellationToken.None);
        Assert.Equal(SidecarProbeResult.Unreachable, probe.Result);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Poll("key", 1, CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Ack(new CommandAck("key", new[] { "c1" }, 1, 1), CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.UpdateSocialSettings(new SocialSettings(), CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.ReadJournal("key", 1, null, null, CancellationToken.None));

        var sync = await client.Sync(new SessionSyncRequest(Campaign, Date, Player, 1), CancellationToken.None);
        Assert.Equal("key", sync.CampaignKey);

        var ack = await client.SendEvents(new EventBatch("key", new BridgeEvent[] { new DayTick(Date, Array.Empty<HeroSnapshot>()) }, 1, 1), CancellationToken.None);
        Assert.Equal(1, ack.ProcessedEvents);
    }

    [Fact]
    public async Task HeavyEndpointsTimeoutWhenHeavyTimeoutExpires()
    {
        var handler = new FakeHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var client = new BridgeHttpClient(
            18420,
            handler,
            fastTimeout: TimeSpan.FromMilliseconds(20),
            heavyTimeout: TimeSpan.FromMilliseconds(40));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.Sync(new SessionSyncRequest(Campaign, Date, Player, 1), CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.SendEvents(new EventBatch("key", Array.Empty<BridgeEvent>(), 1, 1), CancellationToken.None));
    }

    [Fact]
    public async Task CallerCancellationPropagatesAcrossProbeAndSendMethods()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new FakeHandler(async (_, ct) =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var client = new BridgeHttpClient(
            18420,
            handler,
            fastTimeout: TimeSpan.FromSeconds(10),
            heavyTimeout: TimeSpan.FromSeconds(10));

        using var probeCts = new CancellationTokenSource();
        var probeTask = client.ProbeReady(probeCts.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        probeCts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => probeTask);
        Assert.True(probeCts.IsCancellationRequested);

        using var sendCts = new CancellationTokenSource();
        sendCts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.SendEvents(new EventBatch("key", Array.Empty<BridgeEvent>(), 1, 1), sendCts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.Poll("key", 1, sendCts.Token));
    }

    [Fact]
    public async Task ReadJournalRejectsMissingLookupForHeroScopeButAllowsGlobalScope()
    {
        var handler = new FakeHandler(_ => Task.FromResult(Ok(new SocialJournal { Lookup = null })));
        using var client = new BridgeHttpClient(18420, handler);

        var global = await client.ReadJournal("key", 1, heroId: null, participantIds: null, CancellationToken.None);
        Assert.Null(global.Lookup);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() =>
            client.ReadJournal("key", 1, heroId: "hero_a", participantIds: null, CancellationToken.None));
    }

    private static HttpResponseMessage Ok<T>(T value) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(value, options: WireJson.Options) };

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond;

        public FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
            : this((req, _) => respond(req)) { }

        public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) =>
            this.respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request, cancellationToken);
    }
}
