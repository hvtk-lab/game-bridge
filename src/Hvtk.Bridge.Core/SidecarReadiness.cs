using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;

namespace Hvtk.Bridge;

public enum SidecarProbeResult
{
    Ready,
    Incompatible,
    Unreachable,
}

public readonly record struct SidecarProbe(SidecarProbeResult Result, ServerIdentity? Identity, string Detail);

public enum BridgeConnectionState
{
    Connecting,
    Connected,
    Incompatible,
    Unavailable,
}

public static class SidecarReadiness
{
    public const string ExpectedApplication = "hero-ai-server";
    public const int ExpectedProtocolVersion = 1;

    public static async Task<SidecarProbe> ProbeAsync(HttpClient client, CancellationToken ct)
    {
        try
        {
            using var response = await client.GetAsync("/ready", ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return new SidecarProbe(
                    SidecarProbeResult.Incompatible,
                    null,
                    $"Unexpected HTTP {(int)response.StatusCode} from /ready.");
            }

            var identity = await response.Content.ReadFromJsonAsync<ServerIdentity>(WireJson.Options, ct).ConfigureAwait(false);
            if (identity == null)
                return new SidecarProbe(SidecarProbeResult.Incompatible, null, "Empty /ready response.");

            if (identity.Application != ExpectedApplication)
            {
                return new SidecarProbe(
                    SidecarProbeResult.Incompatible,
                    identity,
                    $"Unexpected application '{identity.Application}' (expected '{ExpectedApplication}').");
            }

            if (identity.Status != "ready")
            {
                return new SidecarProbe(
                    SidecarProbeResult.Incompatible,
                    identity,
                    $"Unexpected readiness status '{identity.Status}'.");
            }

            if (identity.ProtocolVersion != ExpectedProtocolVersion)
            {
                return new SidecarProbe(
                    SidecarProbeResult.Incompatible,
                    identity,
                    $"Unsupported protocol version {identity.ProtocolVersion} (expected {ExpectedProtocolVersion}).");
            }

            return new SidecarProbe(SidecarProbeResult.Ready, identity, "ready");
        }
        catch (JsonException ex)
        {
            return new SidecarProbe(SidecarProbeResult.Incompatible, null, $"Invalid /ready payload: {ex.Message}");
        }
        catch (HttpRequestException ex)
        {
            return new SidecarProbe(SidecarProbeResult.Unreachable, null, ex.Message);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            return new SidecarProbe(SidecarProbeResult.Unreachable, null, ex.Message);
        }
    }

    public static bool IsLoopbackPortInUse(int port)
    {
        try
        {
            var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return false;
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            return true;
        }
    }
}
