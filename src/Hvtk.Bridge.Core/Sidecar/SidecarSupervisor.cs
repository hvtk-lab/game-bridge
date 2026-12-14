using System.Diagnostics;

namespace Hvtk.Bridge.Sidecar;

public enum SidecarHostState
{
    Starting,
    RunningOwned,
    ReusingExternal,
    PortConflict,
    Unavailable,
    Stopped,
}

public interface ISidecarProcess : IDisposable
{
    int Id { get; }
    IntPtr Handle { get; }
    bool HasExited { get; }
    int ExitCode { get; }
    Task WaitForExitAsync(CancellationToken ct);
    void CloseStdin();
    void KillTree();
}

internal sealed class OsSidecarProcess : ISidecarProcess
{
    private readonly Process process;
    private readonly Action<string> log;
    private int stdinClosed;

    public OsSidecarProcess(string launcherPath, int port, string? databasePath, Action<string> log)
    {
        this.log = log;
        var fullLauncher = Path.GetFullPath(launcherPath);
        var binDirectory = Path.GetDirectoryName(fullLauncher);
        var sidecarRoot = binDirectory != null && string.Equals(Path.GetFileName(binDirectory), "bin", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(binDirectory)
            : binDirectory;

        var args = $"--port {port} --stop-on-stdin-close";
        if (!string.IsNullOrWhiteSpace(databasePath))
            args += $" --db \"{databasePath}\"";

        var startInfo = new ProcessStartInfo
        {
            FileName = fullLauncher,
            Arguments = args,
            WorkingDirectory = sidecarRoot ?? Environment.CurrentDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                this.log($"[Sidecar] {e.Data}");
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                this.log($"[Sidecar stderr] {e.Data}");
        };
        if (!process.Start())
            throw new InvalidOperationException($"Failed to start sidecar launcher '{fullLauncher}'.");

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public int Id => process.Id;
    public IntPtr Handle => process.HasExited ? IntPtr.Zero : process.Handle;
    public bool HasExited => process.HasExited;
    public int ExitCode => process.ExitCode;

    public Task WaitForExitAsync(CancellationToken ct) => process.WaitForExitAsync(ct);

    public void CloseStdin()
    {
        if (Interlocked.Exchange(ref stdinClosed, 1) != 0)
            return;
        try
        {
            process.StandardInput.Close();
        }
        catch (ObjectDisposedException) { }
        catch (IOException) { }
        catch (InvalidOperationException) { }
    }

    public void KillTree()
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) { }
    }

    public void Dispose()
    {
        CloseStdin();
        process.Dispose();
    }
}

public sealed class SidecarSupervisor : IDisposable
{
    public static readonly TimeSpan[] CrashBackoffs =
    {
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(15),
    };

    private readonly int port;
    private readonly string? launcherPath;
    private readonly string? databasePath;
    private readonly Action<string> log;
    private readonly HttpClient? ownedHttpClient;
    private readonly Func<CancellationToken, Task<SidecarProbe>> probe;
    private readonly Func<int, bool> isPortInUse;
    private readonly Func<string, int, string?, Action<string>, ISidecarProcess> launch;
    private readonly Func<TimeSpan, CancellationToken, Task> delay;
    private readonly TimeSpan readyTimeout;
    private readonly TimeSpan stopTimeout;
    private readonly bool validateLauncherFile;
    private readonly CancellationTokenSource shutdown = new();
    private readonly object processLock = new();

    private Task? runTask;
    private ISidecarProcess? activeProcess;
    private WindowsJobObject? jobObject;
    private int state = (int)SidecarHostState.Starting;
    private int restartCount;
    private int disposed;

    public SidecarSupervisor(
        int port,
        string? launcherPath,
        string? databasePath,
        Action<string> log,
        Func<CancellationToken, Task<SidecarProbe>>? probe = null,
        Func<int, bool>? isPortInUse = null,
        Func<string, int, string?, Action<string>, ISidecarProcess>? launch = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null,
        TimeSpan? readyTimeout = null,
        TimeSpan? stopTimeout = null)
    {
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        this.port = port;
        this.launcherPath = launcherPath;
        this.databasePath = databasePath;
        this.log = log;

        if (probe == null)
        {
            ownedHttpClient = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}"),
                Timeout = TimeSpan.FromSeconds(2),
            };
            this.probe = ct => SidecarReadiness.ProbeAsync(ownedHttpClient, ct);
        }
        else
        {
            this.probe = probe;
        }

        this.isPortInUse = isPortInUse ?? SidecarReadiness.IsLoopbackPortInUse;
        validateLauncherFile = launch == null;
        this.launch = launch ?? ((path, p, db, logger) => new OsSidecarProcess(path, p, db, logger));
        this.delay = delay ?? Task.Delay;
        this.readyTimeout = readyTimeout ?? TimeSpan.FromSeconds(30);
        this.stopTimeout = stopTimeout ?? TimeSpan.FromSeconds(5);
    }

    public SidecarHostState State => (SidecarHostState)Volatile.Read(ref state);
    public int RestartCount => Volatile.Read(ref restartCount);

    private void SetState(SidecarHostState next) => Volatile.Write(ref state, (int)next);

    public void Start()
    {
        if (Volatile.Read(ref disposed) != 0)
            return;
        if (runTask == null)
            runTask = Task.Run(SuperviseAsync);
    }

    private async Task SuperviseAsync()
    {
        var ct = shutdown.Token;
        try
        {
            if (await TryAdoptOrRejectExistingAsync(ct).ConfigureAwait(false))
                return;

            if (string.IsNullOrWhiteSpace(launcherPath) || (validateLauncherFile && !File.Exists(launcherPath)))
            {
                SetState(SidecarHostState.Unavailable);
                log($"Local Hero AI server launcher was not found ({launcherPath ?? "<unset>"}).");
                return;
            }

            jobObject ??= WindowsJobObject.TryCreate(log);

            while (!ct.IsCancellationRequested)
            {
                ISidecarProcess process;
                try
                {
                    process = launch(launcherPath, port, databasePath, log);
                }
                catch (Exception ex)
                {
                    SetState(SidecarHostState.Unavailable);
                    log($"Failed to launch local Hero AI server: {ex.Message}");
                    return;
                }

                lock (processLock)
                {
                    if (ct.IsCancellationRequested)
                    {
                        process.CloseStdin();
                        process.KillTree();
                        process.Dispose();
                        return;
                    }
                    activeProcess = process;
                    if (process.Handle != IntPtr.Zero)
                        jobObject?.TryAssign(process.Handle, log);
                }

                var readyResult = await WaitForOwnedReadyAsync(process, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested)
                    break;

                if (readyResult == SidecarProbeResult.Incompatible)
                {
                    await StopProcessAsync(process).ConfigureAwait(false);
                    ClearActiveProcess(process);
                    SetState(SidecarHostState.PortConflict);
                    return;
                }

                if (readyResult == SidecarProbeResult.Ready)
                {
                    SetState(SidecarHostState.RunningOwned);
                    await process.WaitForExitAsync(ct).ConfigureAwait(false);
                    if (ct.IsCancellationRequested)
                        break;
                }

                var exitCode = process.HasExited ? process.ExitCode : -1;
                ClearActiveProcess(process);
                process.Dispose();

                var attempt = Volatile.Read(ref restartCount);
                if (attempt >= CrashBackoffs.Length)
                {
                    SetState(SidecarHostState.Unavailable);
                    log($"Local Hero AI server exited (code {exitCode}) and reached the maximum of {CrashBackoffs.Length} restarts.");
                    return;
                }

                var wait = CrashBackoffs[attempt];
                Interlocked.Increment(ref restartCount);
                SetState(SidecarHostState.Starting);
                log($"Local Hero AI server exited (code {exitCode}); restarting in {wait.TotalSeconds:0.#}s (attempt {attempt + 1}/{CrashBackoffs.Length}).");

                await delay(wait, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested)
                    break;

                if (await TryAdoptOrRejectExistingAsync(ct).ConfigureAwait(false))
                    return;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    private async Task<bool> TryAdoptOrRejectExistingAsync(CancellationToken ct)
    {
        var initial = await probe(ct).ConfigureAwait(false);
        if (initial.Result == SidecarProbeResult.Ready)
        {
            SetState(SidecarHostState.ReusingExternal);
            log($"Reusing compatible external Hero AI server ({initial.Identity?.Version ?? "unknown"}).");
            return true;
        }
        if (initial.Result == SidecarProbeResult.Incompatible)
        {
            SetState(SidecarHostState.PortConflict);
            log($"Port {port} is occupied by an incompatible service: {initial.Detail}");
            return true;
        }
        if (isPortInUse(port))
        {
            SetState(SidecarHostState.PortConflict);
            log($"Port {port} is already in use by another process.");
            return true;
        }
        return false;
    }

    private async Task<SidecarProbeResult> WaitForOwnedReadyAsync(ISidecarProcess process, CancellationToken ct)
    {
        var deadline = DateTimeOffset.UtcNow + readyTimeout;
        while (!ct.IsCancellationRequested && !process.HasExited)
        {
            var current = await probe(ct).ConfigureAwait(false);
            if (current.Result == SidecarProbeResult.Ready)
            {
                log($"Local Hero AI server ready ({current.Identity?.Version ?? "unknown"}, PID {process.Id}).");
                return SidecarProbeResult.Ready;
            }
            if (current.Result == SidecarProbeResult.Incompatible)
            {
                log($"Local Hero AI server failed compatibility check: {current.Detail}");
                return SidecarProbeResult.Incompatible;
            }
            if (DateTimeOffset.UtcNow >= deadline)
                break;
            await delay(TimeSpan.FromMilliseconds(250), ct).ConfigureAwait(false);
        }
        return SidecarProbeResult.Unreachable;
    }

    private void ClearActiveProcess(ISidecarProcess process)
    {
        lock (processLock)
        {
            if (ReferenceEquals(activeProcess, process))
                activeProcess = null;
        }
    }

    private async Task StopProcessAsync(ISidecarProcess process)
    {
        process.CloseStdin();
        if (!process.HasExited)
        {
            try
            {
                await process.WaitForExitAsync(CancellationToken.None).WaitAsync(stopTimeout).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                log($"Local Hero AI server (PID {process.Id}) did not exit on stdin EOF; terminating process tree.");
                process.KillTree();
            }
        }
        process.Dispose();
    }

    public async Task StopAsync()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
            return;

        shutdown.Cancel();
        ISidecarProcess? process;
        lock (processLock)
        {
            process = activeProcess;
            activeProcess = null;
        }

        if (process != null)
            await StopProcessAsync(process).ConfigureAwait(false);

        if (runTask != null)
        {
            try { await runTask.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        }

        jobObject?.Dispose();
        jobObject = null;
        ownedHttpClient?.Dispose();
        shutdown.Dispose();
        SetState(SidecarHostState.Stopped);
    }

    public void Dispose() => StopAsync().GetAwaiter().GetResult();
}
