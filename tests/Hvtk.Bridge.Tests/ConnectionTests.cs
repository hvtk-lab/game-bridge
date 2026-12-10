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
            Assert.True(session.Enqueue(new BattleEnded(Date, null, $"Battle {i}", true, new[] { "a", "b" })));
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
}
