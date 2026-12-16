using Hvtk.Bridge.Game.Interop;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Commands;

internal static class CommandExecutor
{
    public static void ApplyPending(WorldInterop game, PlayerHandle player, GameDate date,
        IReadOnlyList<ServerCommand> pending, Action<string, int> appliedCommand,
        Action<string> unavailableCommand, Action<string> warn, bool skipWeddingCeremony = false)
    {
        var remaining = 4;
        foreach (var command in pending)
        {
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
                    unavailableCommand(command.CommandId);
                    warn($"Social Bridge received an unsupported command: {unknown.Type}");
                    continue;
                }
                var applied = command switch
                {
                    AdjustRelationMetrics adjust => ApplyMetrics(adjust, player.Id),
                    SetRelation relation => ApplyRelation(game, relation, skipWeddingCeremony, warn),
                    ShowNotification notice => NotificationRenderer.Notify(notice),
                    _ => false,
                };
                if (!applied)
                    continue;
                appliedCommand(command.CommandId, date.GameDay);
            }
            catch (Exception ex)
            {
                unavailableCommand(command.CommandId);
                warn($"Social command {command.CommandId} needs attention: {ex.Message}");
            }
            if (--remaining == 0)
                break;
        }
    }

    private static bool ApplyMetrics(AdjustRelationMetrics command, string player)
    {
        var partner = command.Pair.HeroA == player ? command.Pair.HeroB : command.Pair.HeroA;
        if (command.Pair.HeroA != player && command.Pair.HeroB != player)
            throw new InvalidOperationException("Native metric commands require a player–NPC pair.");
        return WorldInterop.ApplyMetrics(partner, player, command.Delta);
    }

    private static bool ApplyRelation(WorldInterop game, SetRelation command, bool skipWeddingCeremony, Action<string> warn)
    {
        var relationType = PlayerBondEventCatalog.Normalize(command.RelationType);
        if (relationType is not (HeroRelationType.SWORN_SIBLING or HeroRelationType.LOVER or HeroRelationType.SPOUSE))
            return true;
        return game.ApplyBond(command.Pair.HeroA, command.Pair.HeroB, relationType, skipWeddingCeremony, warn);
    }
}
