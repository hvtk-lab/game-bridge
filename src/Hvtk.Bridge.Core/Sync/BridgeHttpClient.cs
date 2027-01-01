using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sidecar;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Hvtk.Bridge.Sync;

internal sealed class BridgeHttpClient : IDisposable
{
    internal static readonly TimeSpan DefaultFastTimeout = TimeSpan.FromSeconds(4);
    internal static readonly TimeSpan DefaultHeavyTimeout = TimeSpan.FromSeconds(15);

    private readonly HttpClient client;
    private readonly TimeSpan fastTimeout;
    private readonly TimeSpan heavyTimeout;

    public BridgeHttpClient(
        int port,
        HttpMessageHandler? handler,
        TimeSpan? fastTimeout = null,
        TimeSpan? heavyTimeout = null)
    {
        if (fastTimeout is { } fast && fast <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(fastTimeout));
        if (heavyTimeout is { } heavy && heavy <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(heavyTimeout));

        this.fastTimeout = fastTimeout ?? DefaultFastTimeout;
        this.heavyTimeout = heavyTimeout ?? DefaultHeavyTimeout;
        client = new HttpClient(handler ?? new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}"),
            Timeout = Timeout.InfiniteTimeSpan,
        };
    }

    internal TimeSpan FastTimeout => fastTimeout;
    internal TimeSpan HeavyTimeout => heavyTimeout;
    internal TimeSpan ClientTimeout => client.Timeout;

    public async Task<SidecarProbe> ProbeReady(CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(fastTimeout);
        try
        {
            return await SidecarReadiness.ProbeAsync(client, timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            return new SidecarProbe(SidecarProbeResult.Unreachable, null, ex.Message);
        }
    }

    public Task<SessionSyncResponse> Sync(SessionSyncRequest request, CancellationToken ct) =>
        Send<SessionSyncResponse>(HttpMethod.Post, "/api/v1/session/sync", request, heavyTimeout, ct);

    public Task<EventAck> SendEvents(EventBatch request, CancellationToken ct) =>
        Send<EventAck>(HttpMethod.Post, "/api/v1/events/batch", request, heavyTimeout, ct);

    public Task<CommandBatch> Poll(string campaignKey, long epoch, CancellationToken ct) =>
        Send<CommandBatch>(HttpMethod.Get,
            $"/api/v1/commands?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}", null, fastTimeout, ct);

    public Task<JsonElement> Ack(CommandAck request, CancellationToken ct) =>
        Send<JsonElement>(HttpMethod.Post, "/api/v1/commands/ack", request, fastTimeout, ct);

    public Task<SocialSettings> UpdateSocialSettings(SocialSettings settings, CancellationToken ct) =>
        Send<SocialSettings>(HttpMethod.Put, "/api/v1/social/settings", settings, fastTimeout, ct);

    public async Task<SocialJournal> ReadJournal(
        string campaignKey,
        long epoch,
        string? heroId,
        string[]? participantIds,
        CancellationToken ct,
        int? limit = null,
        string? category = null)
    {
        var path = $"/api/v1/social/journal?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}";
        if (limit.HasValue)
            path += $"&limit={limit.Value}";
        if (!string.IsNullOrWhiteSpace(category))
            path += $"&category={Uri.EscapeDataString(category)}";
        if (participantIds != null)
            return await Send<SocialJournal>(HttpMethod.Post, path, participantIds, fastTimeout, ct).ConfigureAwait(false);
        if (heroId != null)
            path += $"&heroId={Uri.EscapeDataString(heroId)}";
        var journal = await Send<SocialJournal>(HttpMethod.Get, path, null, fastTimeout, ct).ConfigureAwait(false);
        if (heroId != null && journal.Lookup == null)
            throw new JsonException("Hero journal response omitted lookup payload (incompatible server protocol).");
        return journal;
    }

    public Task<PlayerCrushes> ReadCrushes(string campaignKey, long epoch, CancellationToken ct) =>
        Send<PlayerCrushes>(HttpMethod.Get,
            $"/api/v1/social/crushes?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}", null, fastTimeout, ct);

    public Task<PlayerCrushStatus> SetCrush(string campaignKey, long epoch, string heroId, bool isCrush, CancellationToken ct) =>
        Send<PlayerCrushStatus>(HttpMethod.Put,
            $"/api/v1/social/crushes?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}",
            new SetPlayerCrushRequest(heroId, isCrush), fastTimeout, ct);

    private async Task<T> Send<T>(HttpMethod method, string path, object? payload, TimeSpan timeout, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);
        var requestCt = timeoutCts.Token;

        using var request = new HttpRequestMessage(method, path);
        if (payload != null)
            request.Content = JsonContent.Create(payload, payload.GetType(), options: WireJson.Options);
        using var response = await client.SendAsync(request, requestCt).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            string? code = null;
            long? currentEpoch = null;
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(requestCt).ConfigureAwait(false));
                if (body.RootElement.TryGetProperty("error", out var error))
                    code = error.GetString();
                if (body.RootElement.TryGetProperty("currentEpoch", out var epoch))
                    currentEpoch = epoch.GetInt64();
            }
            throw new BridgeHttpFailure(response.StatusCode, code, currentEpoch);
        }

        return await response.Content.ReadFromJsonAsync<T>(WireJson.Options, requestCt).ConfigureAwait(false)
            ?? throw new JsonException($"Empty response from {path}.");
    }

    public void Dispose() => client.Dispose();
}

internal sealed class BridgeHttpFailure : Exception
{
    public BridgeHttpFailure(HttpStatusCode status, string? code, long? currentEpoch)
        : base($"Sidecar HTTP {(int)status} {code}")
    {
        Status = status;
        Code = code;
        CurrentEpoch = currentEpoch;
    }

    public HttpStatusCode Status { get; }
    public string? Code { get; }
    public long? CurrentEpoch { get; }
}
