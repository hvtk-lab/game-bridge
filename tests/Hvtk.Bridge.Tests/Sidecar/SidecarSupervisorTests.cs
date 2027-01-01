using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sidecar;
using System.Diagnostics;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class SidecarSupervisorTests
{
    private static readonly ServerIdentity CompatibleIdentity = new("hero-ai-server", "0.2.0", WireProtocol.Version, "ready");

    [Fact]
    public async Task ReadinessProbeEnforcesProtocolV3AndRejectsV2()
    {
        Assert.Equal(3, WireProtocol.Version);
        Assert.Equal(3, SidecarReadiness.ExpectedProtocolVersion);
        using var v2Client = new HttpClient(new StubHandler(
            """{"application":"hero-ai-server","version":"0.2.0","protocolVersion":2,"status":"ready"}"""))
        { BaseAddress = new Uri("http://127.0.0.1:18420") };
        var v2 = await SidecarReadiness.ProbeAsync(v2Client, CancellationToken.None);
        Assert.Equal(SidecarProbeResult.Incompatible, v2.Result);
        Assert.Contains("protocol version 2", v2.Detail);

        using var v3Client = new HttpClient(new StubHandler(
            """{"application":"hero-ai-server","version":"0.2.0","protocolVersion":3,"status":"ready"}"""))
        { BaseAddress = new Uri("http://127.0.0.1:18420") };
        var v3 = await SidecarReadiness.ProbeAsync(v3Client, CancellationToken.None);
        Assert.Equal(SidecarProbeResult.Ready, v3.Result);
    }

    private sealed class StubHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            });
    }

    [Fact]
    public async Task ReusesCompatibleExternalServerWithoutLaunchingOrStopping()
    {
        var launched = false;
        using var supervisor = new SidecarSupervisor(
            18420,
            "missing-launcher.bat",
            null,
            _ => { },
            probe: _ => Task.FromResult(new SidecarProbe(SidecarProbeResult.Ready, CompatibleIdentity, "ready")),
            isPortInUse: _ => true,
            launch: (_, _, _, _) =>
            {
                launched = true;
                return new FakeSidecarProcess();
            });

        supervisor.Start();
        await WaitUntil(() => supervisor.State == SidecarHostState.ReusingExternal);
        Assert.False(launched);

        await supervisor.StopAsync();
        Assert.Equal(SidecarHostState.Stopped, supervisor.State);
    }

    [Fact]
    public async Task RejectsIncompatiblePortWithoutLaunching()
    {
        var launched = false;
        using var supervisor = new SidecarSupervisor(
            18420,
            "launcher.bat",
            null,
            _ => { },
            probe: _ => Task.FromResult(new SidecarProbe(SidecarProbeResult.Incompatible, null, "Wrong protocol")),
            isPortInUse: _ => true,
            launch: (_, _, _, _) =>
            {
                launched = true;
                return new FakeSidecarProcess();
            });

        supervisor.Start();
        await WaitUntil(() => supervisor.State == SidecarHostState.PortConflict);
        Assert.False(launched);
    }

    [Fact]
    public async Task RejectsOccupiedNonHttpPortWithoutLaunching()
    {
        var launched = false;
        using var supervisor = new SidecarSupervisor(
            18420,
            "launcher.bat",
            null,
            _ => { },
            probe: _ => Task.FromResult(new SidecarProbe(SidecarProbeResult.Unreachable, null, "Connection refused")),
            isPortInUse: _ => true,
            launch: (_, _, _, _) =>
            {
                launched = true;
                return new FakeSidecarProcess();
            });

        supervisor.Start();
        await WaitUntil(() => supervisor.State == SidecarHostState.PortConflict);
        Assert.False(launched);
    }

    [Fact]
    public async Task OwnedProcessStopsGracefullyViaStdinCloseWithoutRestart()
    {
        var launches = 0;
        var fake = new FakeSidecarProcess { StopOnStdinClose = true };
        using var supervisor = new SidecarSupervisor(
            18420,
            "launcher.bat",
            null,
            _ => { },
            probe: _ => Task.FromResult(launches > 0
                ? new SidecarProbe(SidecarProbeResult.Ready, CompatibleIdentity, "ready")
                : new SidecarProbe(SidecarProbeResult.Unreachable, null, "not started")),
            isPortInUse: _ => false,
            launch: (_, _, _, _) =>
            {
                Interlocked.Increment(ref launches);
                return fake;
            },
            delay: (_, _) => Task.CompletedTask);

        supervisor.Start();
        await WaitUntil(() => supervisor.State == SidecarHostState.RunningOwned);

        await supervisor.StopAsync();
        Assert.True(fake.StdinClosed);
        Assert.False(fake.TreeKilled);
        Assert.Equal(1, launches);
        Assert.Equal(0, supervisor.RestartCount);
        Assert.Equal(SidecarHostState.Stopped, supervisor.State);
    }

    [Fact]
    public async Task OwnedCrashesRetryThreeTimesWith2s5s15sBackoffThenStop()
    {
        var processes = new List<FakeSidecarProcess>();
        var delays = new List<TimeSpan>();
        var currentReady = false;

        using var supervisor = new SidecarSupervisor(
            18420,
            "launcher.bat",
            null,
            _ => { },
            probe: _ => Task.FromResult(Volatile.Read(ref currentReady)
                ? new SidecarProbe(SidecarProbeResult.Ready, CompatibleIdentity, "ready")
                : new SidecarProbe(SidecarProbeResult.Unreachable, null, "down")),
            isPortInUse: _ => false,
            launch: (_, _, _, _) =>
            {
                var p = new FakeSidecarProcess();
                lock (processes)
                    processes.Add(p);
                Volatile.Write(ref currentReady, true);
                return p;
            },
            delay: (span, _) =>
            {
                lock (delays)
                    delays.Add(span);
                return Task.CompletedTask;
            });

        supervisor.Start();

        for (var i = 0; i < 4; i++)
        {
            var expectedCount = i + 1;
            await WaitUntil(() =>
            {
                lock (processes)
                    return processes.Count == expectedCount;
            });
            await WaitUntil(() => supervisor.State == SidecarHostState.RunningOwned);
            Volatile.Write(ref currentReady, false);
            FakeSidecarProcess current;
            lock (processes)
                current = processes[i];
            current.Crash(exitCode: 1);
        }

        await WaitUntil(() => supervisor.State == SidecarHostState.Unavailable);
        Assert.Equal(4, processes.Count);
        Assert.Equal(3, supervisor.RestartCount);
        Assert.Equal(new[] { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15) }, delays);
    }

    [Fact]
    public async Task OwnedProcessThatIgnoresStdinCloseFallsBackToKillTree()
    {
        var fake = new FakeSidecarProcess { StopOnStdinClose = false };
        var launched = false;
        using var supervisor = new SidecarSupervisor(
            18420,
            "launcher.bat",
            null,
            _ => { },
            probe: _ => Task.FromResult(Volatile.Read(ref launched)
                ? new SidecarProbe(SidecarProbeResult.Ready, CompatibleIdentity, "ready")
                : new SidecarProbe(SidecarProbeResult.Unreachable, null, "down")),
            isPortInUse: _ => false,
            launch: (_, _, _, _) =>
            {
                Volatile.Write(ref launched, true);
                return fake;
            },
            delay: (_, _) => Task.CompletedTask,
            stopTimeout: TimeSpan.FromMilliseconds(50));

        supervisor.Start();
        await WaitUntil(() => supervisor.State == SidecarHostState.RunningOwned);

        await supervisor.StopAsync();
        Assert.True(fake.StdinClosed);
        Assert.True(fake.TreeKilled);
    }

    [Fact]
    public void WindowsJobObjectCreatesAndAssignsChildProcessOnWindows()
    {
        if (!OperatingSystem.IsWindows())
            return;

        using var job = WindowsJobObject.TryCreate(message => Assert.Fail(message));
        Assert.NotNull(job);

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c exit 0",
            UseShellExecute = false,
            CreateNoWindow = true,
        });
        Assert.NotNull(process);
        try
        {
            Assert.True(job!.TryAssign(process!.Handle, message => Assert.Fail(message)));
        }
        finally
        {
            process!.WaitForExit(5_000);
        }
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
            await Task.Delay(15, timeout.Token);
    }

    private sealed class FakeSidecarProcess : ISidecarProcess
    {
        private readonly TaskCompletionSource exitTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private static int nextId = 1000;

        public int Id { get; } = Interlocked.Increment(ref nextId);
        public IntPtr Handle => IntPtr.Zero;
        public bool HasExited { get; private set; }
        public int ExitCode { get; private set; }
        public bool StopOnStdinClose { get; init; }
        public bool StdinClosed { get; private set; }
        public bool TreeKilled { get; private set; }

        public Task WaitForExitAsync(CancellationToken ct) => exitTcs.Task.WaitAsync(ct);

        public void CloseStdin()
        {
            StdinClosed = true;
            if (StopOnStdinClose)
                Crash(0);
        }

        public void KillTree()
        {
            TreeKilled = true;
            Crash(-1);
        }

        public void Crash(int exitCode)
        {
            if (HasExited)
                return;
            HasExited = true;
            ExitCode = exitCode;
            exitTcs.TrySetResult();
        }

        public void Dispose()
        {
        }
    }
}
