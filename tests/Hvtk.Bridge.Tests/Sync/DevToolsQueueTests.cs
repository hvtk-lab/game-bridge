using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;
using System.Text.Json;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class DevToolsQueueTests
{
    private static MetricAdjustRequest Request(string heroId = "npc", bool adjust = false) =>
        new(heroId, new RelationMetrics(Favor: 10), adjust);

    [Fact]
    public async Task EnqueuedRequestCompletesWhenGameThreadDrainsIt()
    {
        var queue = new DevToolsQueue();
        var pending = queue.Enqueue(Request(adjust: true));

        Assert.True(queue.TryDequeue(out var item));
        Assert.Same(pending, item);
        item.Completion.TrySetResult(new MetricAdjustResult(
            "npc", true, new RelationMetrics(Favor: 10),
            new RelationMetrics(Favor: 40), new RelationMetrics(Favor: 50)));

        var result = await pending.Completion.Task;
        Assert.Equal(50, result.After.Favor);
        Assert.True(result.Adjust);
        Assert.False(queue.TryDequeue(out _));
    }

    [Fact]
    public async Task FailAllFaultsEveryQueuedRequest()
    {
        var queue = new DevToolsQueue();
        var pending = queue.Enqueue(Request());

        queue.FailAll("world-not-ready");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => pending.Completion.Task);
        Assert.Equal("world-not-ready", ex.Message);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public async Task ConcurrentProducersAllDrain()
    {
        var queue = new DevToolsQueue();
        var pending = Enumerable.Range(0, 32)
            .Select(i => Task.Run(() => queue.Enqueue(Request($"npc-{i}"))))
            .ToArray();
        var items = await Task.WhenAll(pending);

        Assert.Equal(32, queue.Count);
        foreach (var item in items)
            item.Completion.TrySetResult(new MetricAdjustResult(
                item.Request.HeroId, false, item.Request.Delta, new RelationMetrics(), new RelationMetrics()));
        Assert.All(items, item => Assert.True(item.Completion.Task.IsCompletedSuccessfully));
    }

    [Fact]
    public void DevToolsWireRoundTripsWithWebJsonNames()
    {
        var request = new MetricAdjustRequest("npc", new RelationMetrics(Favor: -5, Respect: 3), Adjust: true);
        var json = JsonSerializer.Serialize(request, WireJson.Options);

        Assert.Contains("\"heroId\":\"npc\"", json);
        Assert.Contains("\"adjust\":true", json);
        Assert.Equal(request, JsonSerializer.Deserialize<MetricAdjustRequest>(json, WireJson.Options));

        var result = new MetricAdjustResult(
            "npc",
            true,
            request.Delta,
            new RelationMetrics(Favor: 40),
            new RelationMetrics(Favor: 35),
            new MetricProbeSnapshot(new RelationMetrics(Favor: 40), StageCode: 1, PlayerLevel: 1, DisplayedRelationType: "Acquainted"),
            new MetricProbeSnapshot(new RelationMetrics(Favor: 35), StageCode: 1, PlayerLevel: 1, DisplayedRelationType: "Acquainted"),
            new DevToolsProfileLimits(RespectCap: 300, GratitudeCap: 200, ApprovalCap: 100, SocialEffectsPercent: 118));
        var resultJson = JsonSerializer.Serialize(result, WireJson.Options);
        Assert.Equal(result, JsonSerializer.Deserialize<MetricAdjustResult>(resultJson, WireJson.Options));

        var health = JsonSerializer.Deserialize<DevToolsHealth>(
            "{\"bridgeOnline\":true,\"worldReady\":false,\"playerId\":null}", WireJson.Options);
        Assert.NotNull(health);
        Assert.True(health.BridgeOnline);
        Assert.False(health.WorldReady);
        Assert.Null(health.PlayerId);
    }

    [Fact]
    public async Task CancelledPendingItemIsMarkedCancelledAndCompletesAsCanceled()
    {
        var queue = new DevToolsQueue();
        var pending = queue.Enqueue(Request(adjust: true));

        pending.Cancel();

        Assert.True(pending.IsCancelled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.Completion.Task);
    }
}
