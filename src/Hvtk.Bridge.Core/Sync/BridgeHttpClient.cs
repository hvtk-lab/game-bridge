using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sidecar;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Hvtk.Bridge.Sync;

internal sealed class BridgeHttpClient : IDisposable
{
    private readonly HttpClient client;

    public BridgeHttpClient(int port, HttpMessageHandler? handler)
    {
        client = new HttpClient(handler ?? new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}"),
            Timeout = TimeSpan.FromSeconds(4),
        };
    }

    public Task<SidecarProbe> ProbeReady(CancellationToken ct) =>
        SidecarReadiness.ProbeAsync(client, ct);

    public Task<SessionSyncResponse> Sync(SessionSyncRequest request, CancellationToken ct) =>
        Send<SessionSyncResponse>(HttpMethod.Post, "/api/v1/session/sync", request, ct);

    public Task<EventAck> SendEvents(EventBatch request, CancellationToken ct) =>
        Send<EventAck>(HttpMethod.Post, "/api/v1/events/batch", request, ct);

    public Task<CommandBatch> Poll(string campaignKey, long epoch, CancellationToken ct) =>
        Send<CommandBatch>(HttpMethod.Get,
            $"/api/v1/commands?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}", null, ct);

    public Task<JsonElement> Ack(CommandAck request, CancellationToken ct) =>
        Send<JsonElement>(HttpMethod.Post, "/api/v1/commands/ack", request, ct);

    public Task<SocialSettings> UpdateSocialSettings(SocialSettings settings, CancellationToken ct) =>
        Send<SocialSettings>(HttpMethod.Put, "/api/v1/social/settings", settings, ct);

    public Task<SocialJournal> ReadJournal(string campaignKey, long epoch, string? heroId, string[]? participantIds, CancellationToken ct)
    {
        var path = $"/api/v1/social/journal?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}";
        if (participantIds != null)
            return Send<SocialJournal>(HttpMethod.Post, path, participantIds, ct);
        if (heroId != null)
            path += $"&heroId={Uri.EscapeDataString(heroId)}";
        return Send<SocialJournal>(HttpMethod.Get, path, null, ct);
    }

    public Task<PlayerCrushes> ReadCrushes(string campaignKey, long epoch, CancellationToken ct) =>
        Send<PlayerCrushes>(HttpMethod.Get,
            $"/api/v1/social/crushes?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}", null, ct);

    public Task<PlayerCrushStatus> SetCrush(string campaignKey, long epoch, string heroId, bool isCrush, CancellationToken ct) =>
        Send<PlayerCrushStatus>(HttpMethod.Put,
            $"/api/v1/social/crushes?campaignKey={Uri.EscapeDataString(campaignKey)}&sessionEpoch={epoch}",
            new SetPlayerCrushRequest(heroId, isCrush), ct);

    private async Task<T> Send<T>(HttpMethod method, string path, object? payload, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (payload != null)
            request.Content = JsonContent.Create(payload, payload.GetType(), options: WireJson.Options);
        using var response = await client.SendAsync(request, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            string? code = null;
            long? currentEpoch = null;
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                if (body.RootElement.TryGetProperty("error", out var error))
                    code = error.GetString();
                if (body.RootElement.TryGetProperty("currentEpoch", out var epoch))
                    currentEpoch = epoch.GetInt64();
            }
            throw new BridgeHttpFailure(response.StatusCode, code, currentEpoch);
        }

        return await response.Content.ReadFromJsonAsync<T>(WireJson.Options, ct).ConfigureAwait(false)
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
