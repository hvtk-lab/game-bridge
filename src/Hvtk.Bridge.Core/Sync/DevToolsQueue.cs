using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Sync;

/// <summary>
/// Thread-safe hand-off between the devtools HTTP listener (arbitrary
/// thread) and the game main thread, which alone may touch native hero
/// state. The listener enqueues a request and awaits its completion;
/// the lifecycle coordinator drains the queue inside its frame hook.
/// Pure C# so the hand-off can be unit-tested without the game.
/// </summary>
public sealed class DevToolsQueue
{
    public sealed class Pending
    {
        private int cancelled;

        internal Pending(MetricAdjustRequest request)
        {
            Request = request;
            Completion = new TaskCompletionSource<MetricAdjustResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public MetricAdjustRequest Request { get; }
        public TaskCompletionSource<MetricAdjustResult> Completion { get; }
        public bool IsCancelled => Volatile.Read(ref cancelled) != 0;

        /// <summary>Marks a timed-out request so the game thread skips it instead of mutating late.</summary>
        public void Cancel()
        {
            Interlocked.Exchange(ref cancelled, 1);
            Completion.TrySetCanceled();
        }
    }

    private readonly object gate = new();
    private readonly Queue<Pending> pending = new();

    public int Count
    {
        get { lock (gate) return pending.Count; }
    }

    public Pending Enqueue(MetricAdjustRequest request)
    {
        var item = new Pending(request);
        lock (gate)
            pending.Enqueue(item);
        return item;
    }

    public bool TryDequeue(out Pending item)
    {
        lock (gate)
        {
            if (pending.Count == 0)
            {
                item = null!;
                return false;
            }
            item = pending.Dequeue();
            return true;
        }
    }

    /// <summary>Completes every queued request as unavailable (world gone or plugin unloading).</summary>
    public void FailAll(string reason)
    {
        Pending[] drained;
        lock (gate)
        {
            drained = pending.ToArray();
            pending.Clear();
        }
        foreach (var item in drained)
            item.Completion.TrySetException(new InvalidOperationException(reason));
    }
}
