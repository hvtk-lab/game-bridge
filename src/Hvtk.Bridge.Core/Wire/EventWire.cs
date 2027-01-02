namespace Hvtk.Bridge.Wire;

public abstract record BridgeEvent;
public sealed record DayTick(
    GameDate Date,
    IReadOnlyList<HeroSnapshot> Heroes,
    IReadOnlyDictionary<string, string>? ReferencedHeroNames = null,
    IReadOnlyList<string>? DeceasedHeroIds = null,
    IReadOnlyDictionary<string, NativeClanSnapshot>? ScenarioClans = null,
    IReadOnlyDictionary<string, NativeClanSnapshot>? LiveClans = null,
    NativeHouseholdSnapshot? PlayerHousehold = null,
    NativeScenarioProfileSnapshot? ScenarioProfile = null,
    string? RepairSnapshotId = null,
    NativeHeroIdentitySnapshot? HeroIdentities = null,
    IReadOnlyList<string>? PreBirthDeathHeroIds = null) : BridgeEvent;
public sealed record BattleSide(
    string? FactionId,
    bool Won,
    IReadOnlyList<string> ParticipantIds,
    int? InitialTroops = null,
    int? RemainingTroops = null);
public sealed record BattleEnded(
    GameDate Date,
    string? CityId,
    string CityName,
    string? BattleName,
    IReadOnlyList<BattleSide> Sides) : BridgeEvent;
public sealed record PlayerDecision(string CommandId, int ChoiceIndex, GameDate? Date = null) : BridgeEvent;
public sealed record EventBatch(string CampaignKey, IReadOnlyList<BridgeEvent> Events, long? SessionEpoch = null, long? BatchSequence = null, int SchemaVersion = 1);
public sealed record EventAck(int ProcessedEvents, int QueuedCommands, bool Accepted = true);
