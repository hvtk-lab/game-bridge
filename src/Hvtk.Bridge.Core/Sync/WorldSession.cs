using Hvtk.Bridge.Wire;
namespace Hvtk.Bridge.Sync;

public sealed class WorldSession
{
    private const int OutboxCapacity = 32;
    private readonly object gate = new();
    private readonly List<BridgeEvent> outbox = new();
    private readonly Dictionary<string, int> applied = new();
    private readonly Dictionary<string, BondRepairResult> repairResults = new();
    private readonly HashSet<string> submittedChoices = new();
    private readonly HashSet<string> unavailable = new();
    private IReadOnlyList<ServerCommand> polledCommands = Array.Empty<ServerCommand>();
    private SessionSyncRequest syncRequest;

    internal WorldSession(SessionSyncRequest request)
    {
        syncRequest = request;
    }

    internal SessionSyncRequest SyncRequest
    {
        get { lock (gate) return syncRequest; }
    }

    // Polling and partial repair retries can span multiple day captures while identity state is unchanged.
    public string RepairSnapshotId { get; } = Guid.NewGuid().ToString("N");

    public string ComputeRepairSnapshotId(
        NativeHeroIdentitySnapshot? identities,
        IReadOnlySet<string>? activeHeroIds = null) =>
        HeroIdentityNormalizer.ComputeRepairSnapshotToken(RepairSnapshotId, identities, activeHeroIds);

    public void ObserveDate(GameDate date)
    {
        lock (gate)
            AdvanceDate(date);
    }

    internal void SetEpoch(long epoch)
    {
        lock (gate)
            syncRequest = syncRequest with { SessionEpoch = epoch };
    }

    private void AdvanceDate(GameDate date)
    {
        if (date.GameDay > syncRequest.CurrentDate.GameDay)
            syncRequest = syncRequest with { CurrentDate = date };
    }

    internal CancellationTokenSource Ended { get; } = new();
    internal string? CampaignKey { get; set; }
    internal long Sequence { get; set; } = 1;
    internal BridgeEvent[]? InFlight { get; set; }
    internal DateTimeOffset NextPoll { get; set; }

    public bool Enqueue(BridgeEvent item)
    {
        lock (gate)
        {
            if (Ended.IsCancellationRequested)
                return false;
            if (item is PlayerDecision decision)
            {
                if (outbox.Count >= OutboxCapacity || !submittedChoices.Add(decision.CommandId))
                    return false;
            }
            else if (outbox.Count >= OutboxCapacity - 1)
            {
                var oldestSnapshot = outbox.FindIndex(e => e is DayTick);
                if (oldestSnapshot < 0)
                    return false;
                outbox.RemoveAt(oldestSnapshot);
            }
            outbox.Add(item);
            if (item is DayTick tick)
                AdvanceDate(tick.Date);
            return true;
        }
    }

    public IReadOnlyList<ServerCommand> PendingCommands()
    {
        lock (gate)
            return polledCommands.Where(c =>
                !applied.ContainsKey(c.CommandId) &&
                !submittedChoices.Contains(c.CommandId) &&
                !unavailable.Contains(c.CommandId)).ToArray();
    }

    public void AppliedCommand(string id, int gameDay)
    {
        lock (gate)
            applied[id] = gameDay;
    }

    public void AppliedRepairCommand(BondRepairResult result, int gameDay)
    {
        lock (gate)
        {
            applied[result.CommandId] = gameDay;
            repairResults[result.CommandId] = result;
        }
    }

    public void UnavailableCommand(string id)
    {
        lock (gate)
            unavailable.Add(id);
    }

    internal BridgeEvent[] DrainEvents()
    {
        lock (gate)
        {
            var events = outbox.ToArray();
            outbox.Clear();
            return events;
        }
    }

    internal (int Day, string[] Ids, BondRepairResult[]? RepairResults)? PendingAcks()
    {
        lock (gate)
        {
            if (applied.Count == 0)
                return null;
            var day = applied.First().Value;
            var ids = applied.Where(entry => entry.Value == day).Take(64).Select(entry => entry.Key).ToArray();
            var repairs = ids
                .Where(repairResults.ContainsKey)
                .Select(id => repairResults[id])
                .ToArray();
            return (day, ids, repairs.Length > 0 ? repairs : null);
        }
    }

    internal void ConfirmAcks(string[] ids)
    {
        lock (gate)
        {
            var acknowledged = ids.ToHashSet();
            polledCommands = polledCommands.Where(c => !acknowledged.Contains(c.CommandId)).ToArray();
            foreach (var id in ids)
            {
                applied.Remove(id);
                repairResults.Remove(id);
            }
        }
    }

    internal void ReplaceCommands(IReadOnlyList<ServerCommand> commands)
    {
        lock (gate)
        {
            polledCommands = commands;
            var presentIds = commands.Select(c => c.CommandId).ToHashSet();
            submittedChoices.IntersectWith(presentIds);
            unavailable.IntersectWith(presentIds);
        }
    }

    internal void ResetConnection()
    {
        lock (gate)
        {
            CampaignKey = null;
            Sequence = 1;
            polledCommands = Array.Empty<ServerCommand>();
            applied.Clear();
            repairResults.Clear();
            unavailable.Clear();
        }
    }
}
