using System.Diagnostics;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Commands;

internal static class CommandExecutor
{
    private const double InitialBackoffSeconds = 1.0;
    private const double MaxBackoffSeconds = 30.0;

    private readonly record struct RetryState(long NextRetryTimestamp, double DelaySeconds);

    private static readonly Dictionary<string, RetryState> RetryStates = new(StringComparer.Ordinal);

    public static void Reset() => RetryStates.Clear();

    public static void ApplyPending(WorldInterop game, PlayerHandle player, GameDate date,
        IReadOnlyList<ServerCommand> pending, Action<string, int> appliedCommand,
        Action<string> unavailableCommand, Action<string> warn,
        Action<BondRepairResult, int>? appliedRepairCommand = null, string? repairSnapshotId = null,
        NativeHeroIdentitySnapshot? liveIdentities = null,
        IReadOnlySet<string>? liveActiveHeroIds = null,
        IReadOnlySet<string>? liveDeceasedHeroIds = null)
    {
        PruneRetryStates(pending);
        var now = Stopwatch.GetTimestamp();
        var remaining = 4;
        foreach (var command in pending)
        {
            if (RetryStates.TryGetValue(command.CommandId, out var retryState) && now < retryState.NextRetryTimestamp)
                continue;

            try
            {
                if (command is PromptPlayerChoice prompt)
                {
                    if (prompt.Choices.Count == 0)
                        throw new InvalidOperationException("The social prompt has no choices.");
                    continue;
                }
                if (command is UnknownCommand unknown)
                {
                    RetryStates.Remove(command.CommandId);
                    unavailableCommand(command.CommandId);
                    warn($"Social Bridge received an unsupported command: {unknown.Type}");
                    continue;
                }
                if (command is RevokeRelation revoke)
                {
                    var result = BondRepairVerifier.CheckIdentityFence(
                            revoke, repairSnapshotId, liveIdentities, liveActiveHeroIds, liveDeceasedHeroIds)
                        ?? game.RevokeBond(
                            revoke.CommandId,
                            revoke.Pair.HeroA,
                            revoke.Pair.HeroB,
                            revoke.Relation,
                            revoke.RestoredLevelAToB,
                            revoke.RestoredLevelBToA,
                            warn);
                    if (result.Status is BondRepairStatus.APPLIED or BondRepairStatus.ALREADY_APPLIED)
                    {
                        RetryStates.Remove(command.CommandId);
                        if (appliedRepairCommand != null)
                            appliedRepairCommand(result, date.GameDay);
                        else
                            appliedCommand(command.CommandId, date.GameDay);
                    }
                    else if (result.Status == BondRepairStatus.INCOMPLETE)
                    {
                        ScheduleNextRetry(command.CommandId, now);
                        // Report the partial result. The server keeps the command pending for the next poll.
                        appliedRepairCommand?.Invoke(result, date.GameDay);
                        warn($"Bond repair {command.CommandId} incomplete ({result.Reason ?? "verify_failed"}); will retry safely.");
                    }
                    else
                    {
                        RetryStates.Remove(command.CommandId);
                        if (appliedRepairCommand != null)
                            appliedRepairCommand(result, date.GameDay);
                        else
                            unavailableCommand(command.CommandId);
                        warn($"Bond repair {command.CommandId} stopped ({result.Status}: {result.Reason ?? "protected"}).");
                    }
                    if (--remaining == 0)
                        break;
                    continue;
                }
                var applied = command switch
                {
                    AdjustRelationMetrics adjust => ApplyMetrics(game, adjust, player.Id),
                    SetRelation relation => ApplyRelation(game, relation, warn),
                    ShowNotification notice => NotificationRenderer.Notify(notice),
                    _ => false,
                };
                if (!applied)
                {
                    ScheduleNextRetry(command.CommandId, now);
                    continue;
                }
                RetryStates.Remove(command.CommandId);
                appliedCommand(command.CommandId, date.GameDay);
            }
            catch (Exception ex)
            {
                RetryStates.Remove(command.CommandId);
                unavailableCommand(command.CommandId);
                warn($"Social command {command.CommandId} needs attention: {ex.Message}");
            }
            if (--remaining == 0)
                break;
        }
    }

    private static void ScheduleNextRetry(string commandId, long now)
    {
        var delaySeconds = RetryStates.TryGetValue(commandId, out var existing)
            ? Math.Min(existing.DelaySeconds * 2.0, MaxBackoffSeconds)
            : InitialBackoffSeconds;
        var nextTimestamp = now + (long)(delaySeconds * Stopwatch.Frequency);
        RetryStates[commandId] = new RetryState(nextTimestamp, delaySeconds);
    }

    private static void PruneRetryStates(IReadOnlyList<ServerCommand> pending)
    {
        if (RetryStates.Count == 0)
            return;
        if (pending.Count == 0)
        {
            RetryStates.Clear();
            return;
        }
        var activeIds = new HashSet<string>(pending.Count, StringComparer.Ordinal);
        foreach (var command in pending)
            activeIds.Add(command.CommandId);
        List<string>? stale = null;
        foreach (var id in RetryStates.Keys)
        {
            if (!activeIds.Contains(id))
                (stale ??= new List<string>()).Add(id);
        }
        if (stale != null)
        {
            foreach (var id in stale)
                RetryStates.Remove(id);
        }
    }

    private static bool ApplyMetrics(WorldInterop game, AdjustRelationMetrics command, string player)
    {
        var partner = command.Pair.HeroA == player ? command.Pair.HeroB : command.Pair.HeroA;
        if (command.Pair.HeroA != player && command.Pair.HeroB != player)
            throw new InvalidOperationException("Native metric commands require a player–NPC pair.");
        return game.ApplyMetrics(partner, player, command);
    }

    private static bool ApplyRelation(WorldInterop game, SetRelation command, Action<string> warn) =>
        game.ApplyBond(command.CommandId, command.Pair.HeroA, command.Pair.HeroB, command.Relation, warn);
}
