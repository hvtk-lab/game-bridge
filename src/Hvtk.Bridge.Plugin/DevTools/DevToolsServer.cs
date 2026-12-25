#if HVTK_DEVTOOLS
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.DevTools;

/// <summary>
/// Loopback-only HTTP endpoint for the game-companion Command
/// Playground. Compiled in only for dev builds (DevTools=true); the
/// production plugin contains none of this code. Metric mutations are
/// never executed here: requests are queued onto DevToolsQueue and the
/// world lifecycle coordinator applies them on the game main thread,
/// then this server answers with the before/after counters.
/// </summary>
internal sealed class DevToolsServer : IDisposable
{
    private static readonly TimeSpan ExecutionTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);
    private const int MaxContentLength = 65536;

    private readonly TcpListener listener;
    private readonly DevToolsQueue queue;
    private readonly Func<DevToolsHealth> health;
    private readonly Func<DevToolsRoster?> roster;
    private readonly Action<string> log;
    private readonly CancellationTokenSource shutdown = new();
    private Task? acceptLoop;

    public DevToolsServer(int port, DevToolsQueue queue,
        Func<DevToolsHealth> health, Func<DevToolsRoster?> roster, Action<string> log)
    {
        this.queue = queue;
        this.health = health;
        this.roster = roster;
        this.log = log;
        listener = new TcpListener(IPAddress.Loopback, port);
        Port = port;
    }

    public int Port { get; }

    public void Start()
    {
        listener.Start();
        acceptLoop = Task.Run(AcceptLoopAsync);
        log($"Social Bridge devtools listening on 127.0.0.1:{Port}.");
    }

    public void Dispose()
    {
        shutdown.Cancel();
        listener.Stop();
        queue.FailAll("world-not-ready");
        try { acceptLoop?.Wait(TimeSpan.FromSeconds(2)); } catch { /* shutting down */ }
        shutdown.Dispose();
    }

    private async Task AcceptLoopAsync()
    {
        while (!shutdown.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await listener.AcceptTcpClientAsync(shutdown.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) { return; }
            catch (SocketException) { return; }
            _ = Task.Run(() => HandleClientAsync(client));
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                await using var stream = client.GetStream();
                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token);
                readCts.CancelAfter(ReadTimeout);
                var request = await ReadRequestAsync(stream, readCts.Token).ConfigureAwait(false);
                if (request == null)
                    return;
                var (status, payload) = await RouteAsync(request).ConfigureAwait(false);
                await WriteResponseAsync(stream, status, payload, shutdown.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                log($"Social Bridge devtools request failed: {ex.Message}");
            }
        }
    }

    private sealed record HttpRequestData(string Method, string Path, string? Body);

    private async Task<(int Status, object Payload)> RouteAsync(HttpRequestData request)
    {
        try
        {
            switch ((request.Method, request.Path))
            {
                case ("GET", "/api/devtools/health"):
                    return (200, health());
                case ("GET", "/api/devtools/heroes"):
                    return roster() is { } snapshot
                        ? (200, snapshot)
                        : (409, new DevToolsError("world-not-ready"));
                case ("POST", "/api/devtools/metrics"):
                    return await ExecuteMetricAsync(request.Body).ConfigureAwait(false);
                default:
                    return (404, new DevToolsError("not-found"));
            }
        }
        catch (Exception ex)
        {
            return (500, new DevToolsError(ex.Message));
        }
    }

    private async Task<(int Status, object Payload)> ExecuteMetricAsync(string? body)
    {
        MetricAdjustRequest? adjustRequest;
        try
        {
            adjustRequest = body == null ? null : JsonSerializer.Deserialize<MetricAdjustRequest>(body, WireJson.Options);
        }
        catch (JsonException ex)
        {
            return (400, new DevToolsError($"invalid-request: {ex.Message}"));
        }
        if (adjustRequest == null || string.IsNullOrWhiteSpace(adjustRequest.HeroId))
            return (400, new DevToolsError("invalid-request: heroId is required."));
        var delta = adjustRequest.Delta ?? new RelationMetrics();
        if (delta.Favor == 0 && delta.Respect == 0 && delta.Gratitude == 0 && delta.Approval == 0)
            return (400, new DevToolsError("invalid-request: delta must not be all zero."));
        adjustRequest = adjustRequest with { Delta = delta };

        if (!health().WorldReady)
            return (409, new DevToolsError("world-not-ready"));

        var pending = queue.Enqueue(adjustRequest);
        using var timeout = new CancellationTokenSource(ExecutionTimeout);
        try
        {
            var result = await pending.Completion.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
            return (200, result);
        }
        catch (OperationCanceledException)
        {
            pending.Cancel();
            return (504, new DevToolsError("execution-timeout"));
        }
        catch (InvalidOperationException ex) when (ex.Message == "hero-not-found")
        {
            return (404, new DevToolsError("hero-not-found"));
        }
        catch (InvalidOperationException ex) when (ex.Message == "invalid-target")
        {
            return (400, new DevToolsError("invalid-target: metric probes target an NPC toward the player."));
        }
        catch (Exception ex)
        {
            return (500, new DevToolsError(ex.Message));
        }
    }

    private static async Task<HttpRequestData?> ReadRequestAsync(NetworkStream stream, CancellationToken ct)
    {
        var headerBytes = new List<byte>(4096);
        var buffer = new byte[4096];
        var headerEnd = -1;
        while (headerEnd < 0)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0)
                return null;
            headerBytes.AddRange(buffer.Take(read));
            if (headerBytes.Count > 16384)
                return null;
            headerEnd = IndexOfHeaderEnd(headerBytes);
        }

        var headerText = Encoding.ASCII.GetString(headerBytes.Take(headerEnd).ToArray());
        var lines = headerText.Split("\r\n");
        var requestLine = lines[0].Split(' ');
        if (requestLine.Length < 2)
            return null;
        var method = requestLine[0];
        var rawPath = requestLine[1];
        var path = rawPath.Split('?')[0];

        var contentLength = 0;
        foreach (var line in lines.Skip(1))
        {
            var separator = line.IndexOf(':');
            if (separator > 0 && line[..separator].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                int.TryParse(line[(separator + 1)..].Trim(), out contentLength);
        }

        if (contentLength < 0 || contentLength > MaxContentLength)
            return null;

        var bodyBytes = headerBytes.Skip(headerEnd + 4).Take(contentLength).ToList();
        while (bodyBytes.Count < contentLength)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0)
                break;
            bodyBytes.AddRange(buffer.Take(read));
        }
        var body = contentLength > 0 ? Encoding.UTF8.GetString(bodyBytes.Take(contentLength).ToArray()) : null;
        return new HttpRequestData(method, path, body);
    }

    private static int IndexOfHeaderEnd(List<byte> bytes)
    {
        for (var i = 0; i + 3 < bytes.Count; i++)
            if (bytes[i] == (byte)'\r' && bytes[i + 1] == (byte)'\n' && bytes[i + 2] == (byte)'\r' && bytes[i + 3] == (byte)'\n')
                return i;
        return -1;
    }

    private static async Task WriteResponseAsync(NetworkStream stream, int status, object payload, CancellationToken ct)
    {
        var body = JsonSerializer.Serialize(payload, payload.GetType(), WireJson.Options);
        var reason = status switch
        {
            200 => "OK",
            400 => "Bad Request",
            404 => "Not Found",
            409 => "Conflict",
            504 => "Gateway Timeout",
            _ => "Internal Server Error",
        };
        var head = $"HTTP/1.1 {status} {reason}\r\nContent-Type: application/json\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), ct).ConfigureAwait(false);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(body), ct).ConfigureAwait(false);
    }
}
#endif
