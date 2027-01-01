using System.Text.Json;

namespace Hvtk.Bridge.Wire;

public abstract record ServerCommand(string CommandId);
public sealed record AdjustRelationMetrics : ServerCommand
{
    public AdjustRelationMetrics(string commandId, HeroPair pair, RelationMetrics? delta = null) : base(commandId)
    {
        Pair = pair;
        Delta = delta ?? new RelationMetrics();
    }

    public HeroPair Pair { get; init; }
    public RelationMetrics Delta { get; init; }
}
public sealed record SetRelation(string CommandId, HeroPair Pair, BondType Relation) : ServerCommand(CommandId);
public sealed record RevokeRelation(
    string CommandId,
    HeroPair Pair,
    BondType Relation,
    RelationLevel? RestoredLevelAToB = null,
    RelationLevel? RestoredLevelBToA = null,
    string? RepairSnapshotId = null) : ServerCommand(CommandId);
public sealed record ShowNotification(
    string CommandId, LocalizedText Title, LocalizedText Message, NotificationImportance Importance = NotificationImportance.DEFAULT,
    string? SubjectHeroId = null) : ServerCommand(CommandId);
public sealed record PromptPlayerChoice(
    string CommandId, LocalizedText Title, LocalizedText Description, IReadOnlyList<LocalizedText> Choices) : ServerCommand(CommandId);
public sealed record UnknownCommand(string CommandId, string Type, JsonElement Payload) : ServerCommand(CommandId);
public sealed record CommandBatch(
    string CampaignKey,
    IReadOnlyList<ServerCommand> Commands,
    int SchemaVersion = CommandBatch.CurrentSchemaVersion)
{
    public const int CurrentSchemaVersion = 1;
}
public enum BondRepairStatus
{
    APPLIED,
    ALREADY_APPLIED,
    SUPERSEDED,
    INCOMPLETE,
    SKIPPED_PROTECTED,
}

public sealed record BondRepairResult(
    string CommandId,
    HeroPair Pair,
    BondRepairStatus Status,
    RelationLevel? RestoredLevelAToB = null,
    RelationLevel? RestoredLevelBToA = null,
    string? Reason = null);

public sealed record CommandAck(
    string CampaignKey,
    IReadOnlyList<string> CommandIds,
    long? SessionEpoch = null,
    int? AppliedGameDay = null,
    IReadOnlyList<BondRepairResult>? RepairResults = null,
    int SchemaVersion = 1);
