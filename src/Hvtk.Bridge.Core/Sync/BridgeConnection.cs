using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sidecar;
using System.Net;
using System.Text.Json;

namespace Hvtk.Bridge.Sync;

public enum BridgeConnectionState
{
    Connecting,
    Connected,
    Incompatible,
    Unavailable,
}

public sealed class BridgeConnection : IDisposable
{
    private readonly BridgeHttpClient http;
    private readonly CancellationTokenSource shutdown = new();
    private readonly Action<string> log;
    private WorldSession? current;
    private SocialSettings desiredSettings = new();
    private SocialSettings? appliedSettings;
    private bool settingsUnsupported;
    private long lastEpoch;
    private int state = (int)BridgeConnectionState.Connecting;

    public BridgeConnectionState State => (BridgeConnectionState)Volatile.Read(ref state);

    private void SetState(BridgeConnectionState next) => Volatile.Write(ref state, (int)next);

    public BridgeConnection(int port, Action<string> log, HttpMessageHandler? handler = null)
    {
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        this.log = log;
        http = new BridgeHttpClient(port, handler);
        _ = Task.Run(Run);
    }

    public WorldSession EnterWorld(CampaignRef campaign, GameDate date, HeroRef player)
    {
        var session = new WorldSession(new SessionSyncRequest(campaign, date, player, NextEpoch()));
        Interlocked.Exchange(ref current, session)?.Ended.Cancel();
        return session;
    }

    public void LeaveWorld() => Interlocked.Exchange(ref current, null)?.Ended.Cancel();

    public async Task<SocialJournal> ReadJournal(
        WorldSession session,
        string? heroId,
        CancellationToken ct,
        string[]? participantIds = null,
        int? limit = null,
        string? category = null)
    {
        if (session != Volatile.Read(ref current) || session.CampaignKey is not { } key)
            throw new InvalidOperationException("The game campaign has not synchronized yet.");
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, session.Ended.Token);
        return await http.ReadJournal(key, session.SyncRequest.SessionEpoch!.Value, heroId, participantIds, linked.Token, limit, category).ConfigureAwait(false);
    }

    public async Task<PlayerCrushes> ReadCrushes(WorldSession session, CancellationToken ct)
    {
        if (session != Volatile.Read(ref current) || session.CampaignKey is not { } key)
            throw new InvalidOperationException("The game campaign has not synchronized yet.");
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, session.Ended.Token);
        return await http.ReadCrushes(key, session.SyncRequest.SessionEpoch!.Value, linked.Token).ConfigureAwait(false);
    }

    public async Task<PlayerCrushStatus> SetCrush(WorldSession session, string heroId, bool isCrush, CancellationToken ct)
    {
        if (session != Volatile.Read(ref current) || session.CampaignKey is not { } key)
            throw new InvalidOperationException("The game campaign has not synchronized yet.");
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, session.Ended.Token);
        return await http.SetCrush(key, session.SyncRequest.SessionEpoch!.Value, heroId, isCrush, linked.Token).ConfigureAwait(false);
    }

    public void SetSocialSettings(SocialSettings settings) => Volatile.Write(ref desiredSettings, settings);

    private async Task SyncSettings(bool simulationPending, CancellationToken ct)
    {
        var desired = Volatile.Read(ref desiredSettings);
        // A restart between polls can preserve the database session but lose in-memory settings.
        if (settingsUnsupported || (!simulationPending && desired == appliedSettings))
            return;
        try
        {
            await http.UpdateSocialSettings(desired, ct).ConfigureAwait(false);
            appliedSettings = desired;
        }
        catch (BridgeHttpFailure failure) when (failure.Status == HttpStatusCode.NotFound)
        {
            settingsUnsupported = true;
            log("This server does not support simulation settings. Using server defaults.");
        }
    }

    private long NextEpoch(long serverEpoch = 0)
    {
        long prior;
        long next;
        do
        {
            prior = Interlocked.Read(ref lastEpoch);
            next = Math.Max(Math.Max(prior, serverEpoch) + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        } while (Interlocked.CompareExchange(ref lastEpoch, next, prior) != prior);
        return next;
    }

    private async Task Run()
    {
        var lifetime = shutdown.Token;
        WorldSession? previous = null;
        var backoff = 250;
        string? lastError = null;
        try
        {
            while (!lifetime.IsCancellationRequested)
            {
                var session = Volatile.Read(ref current);
                if (session != previous)
                {
                    backoff = 250;
                    lastError = null;
                    previous = session;
                }
                if (session == null)
                {
                    await Task.Delay(250, lifetime).ConfigureAwait(false);
                    continue;
                }

                using var linked = CancellationTokenSource.CreateLinkedTokenSource(lifetime, session.Ended.Token);
                var ct = linked.Token;
                try
                {
                    await Pump(session, ct).ConfigureAwait(false);
                    SetState(BridgeConnectionState.Connected);
                    if (lastError != null)
                        log("Social sidecar connection restored.");
                    lastError = null;
                    backoff = 250;
                    await Task.Delay(250, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
                catch (BridgeHttpFailure failure) when (failure.Code == "stale_session")
                {
                    SetState(BridgeConnectionState.Unavailable);
                    session.ResetConnection();
                    session.SetEpoch(NextEpoch(failure.CurrentEpoch ?? 0));
                    if (lastError != failure.Message)
                        log("Social sidecar session epoch renewed after a stale session.");
                    lastError = failure.Message;
                    backoff = 250;
                }
                catch (BridgeHttpFailure failure) when (failure.Code is "unsupported_protocol" or "incompatible_server")
                {
                    SetState(BridgeConnectionState.Incompatible);
                    if (lastError != failure.Message)
                        log($"Social sidecar incompatible: {failure.Message}");
                    lastError = failure.Message;
                    await DelayBackoff(backoff, ct).ConfigureAwait(false);
                    backoff = Math.Min(10_000, backoff * 2);
                }
                catch (BridgeHttpFailure failure) when (failure.Code == "session_required" || failure.Status == HttpStatusCode.NotFound)
                {
                    SetState(BridgeConnectionState.Unavailable);
                    session.ResetConnection();
                    await DelayBackoff(backoff, ct).ConfigureAwait(false);
                    backoff = Math.Min(10_000, backoff * 2);
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or BridgeHttpFailure)
                {
                    SetState(BridgeConnectionState.Unavailable);
                    if (lastError != ex.Message)
                        log($"Social sidecar unavailable: {ex.Message}");
                    lastError = ex.Message;
                    await DelayBackoff(backoff, ct).ConfigureAwait(false);
                    backoff = Math.Min(10_000, backoff * 2);
                }
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        finally
        {
            http.Dispose();
        }
    }

    private static async Task DelayBackoff(int milliseconds, CancellationToken ct)
    {
        try { await Task.Delay(milliseconds, ct).ConfigureAwait(false); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    private async Task Pump(WorldSession session, CancellationToken ct)
    {
        if (session.CampaignKey == null || State != BridgeConnectionState.Connected)
        {
            appliedSettings = null;
            settingsUnsupported = false;
            var probe = await http.ProbeReady(ct).ConfigureAwait(false);
            if (probe.Result == SidecarProbeResult.Incompatible)
            {
                SetState(BridgeConnectionState.Incompatible);
                throw new BridgeHttpFailure(HttpStatusCode.Conflict, "incompatible_server", null);
            }
            if (probe.Result == SidecarProbeResult.Unreachable)
            {
                SetState(BridgeConnectionState.Unavailable);
                throw new HttpRequestException(probe.Detail);
            }
        }

        var syncRequest = session.SyncRequest;
        var epoch = syncRequest.SessionEpoch!.Value;
        if (session.CampaignKey is not { } key)
        {
            var response = await http.Sync(syncRequest, ct).ConfigureAwait(false);
            if (response.SessionEpoch != epoch || string.IsNullOrWhiteSpace(response.CampaignKey))
                throw new JsonException("The server does not support Social Engine session retries.");
            key = session.CampaignKey = response.CampaignKey;
            log($"Social campaign connected ({response.ServerVersion}).");
        }

        if (session.PendingAcks() is { } acknowledgement)
        {
            await http.Ack(new CommandAck(key, acknowledgement.Ids, epoch, acknowledgement.Day, acknowledgement.RepairResults), ct).ConfigureAwait(false);
            session.ConfirmAcks(acknowledgement.Ids);
        }

        session.InFlight ??= session.DrainEvents();
        await SyncSettings(session.InFlight.Any(item => item is DayTick or PlayerDecision), ct).ConfigureAwait(false);
        if (session.InFlight.Length > 0)
        {
            var request = new EventBatch(key, session.InFlight, epoch, session.Sequence);
            var response = await http.SendEvents(request, ct).ConfigureAwait(false);
            if (!response.Accepted || response.ProcessedEvents != session.InFlight.Length)
                throw new JsonException("The server returned an unexpected event receipt.");
            session.Sequence++;
        }
        session.InFlight = null;

        if (DateTimeOffset.UtcNow < session.NextPoll)
            return;
        var commands = await http.Poll(key, epoch, ct).ConfigureAwait(false);
        if (commands.CampaignKey != key)
            throw new JsonException($"The polled commands campaign '{commands.CampaignKey}' did not match active campaign '{key}'.");
        if (commands.SchemaVersion != CommandBatch.CurrentSchemaVersion)
            throw new JsonException($"Unsupported command batch schemaVersion {commands.SchemaVersion} (expected {CommandBatch.CurrentSchemaVersion}).");
        session.ReplaceCommands(commands.Commands);
        session.NextPoll = DateTimeOffset.UtcNow.AddSeconds(1);
    }

    public void Dispose()
    {
        LeaveWorld();
        shutdown.Cancel();
    }
}
