using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hvtk.Bridge.Wire;

public sealed record GameDate(int Year, int Month, int Day)
{
    [JsonIgnore]
    public int GameDay => Year * 372 + (Month - 1) * 31 + Day;
}

public sealed record CampaignRef(string PlayerId, string ScenarioId, string PlayerName, int BirthYear, string? BranchId = null);
public sealed record HeroRef(string HeroId, string Name, string? FactionId = null);
public sealed record SessionSyncRequest(CampaignRef Campaign, GameDate CurrentDate, HeroRef PlayerHero, long? SessionEpoch = null, int SchemaVersion = 1);
public sealed record SessionSyncResponse(string CampaignKey, string ServerVersion, int? RewoundFromDay = null, long? SessionEpoch = null);
public sealed record ServerIdentity(string Application, string Version, int ProtocolVersion, string Status);
public sealed record SocialSettings(
    int InteractionsPerHeroPerYear = 15,
    int SocialIntervalDays = 7,
    int MaxSwornSiblings = 3,
    int MaxRomanceAgeGap = 15,
    int AnnualDecayRatePercent = 5,
    string ConflictLevel = "NORMAL");
public sealed record RelationMetrics(int Favor = 0, int Respect = 0, int Gratitude = 0, int Approval = 0);
public sealed record SocialRelationship(HeroRef HeroA, HeroRef HeroB, HeroRelationType RelationType, RelationMetrics Metrics, string? RelationLevel = null);
public sealed record SocialReason(string Code, IReadOnlyDictionary<string, string>? Params = null)
{
    public IReadOnlyDictionary<string, string> Params { get; init; } = Params ?? new Dictionary<string, string>();
}
public sealed record SocialEvent(
    long Id,
    GameDate Date,
    string Category,
    string Description,
    LocalizedText? LocalizedDescription = null,
    SocialReason? PrimaryReason = null,
    IReadOnlyList<SocialReason>? ReasonDetails = null)
{
    public IReadOnlyList<SocialReason> ReasonDetails { get; init; } = ReasonDetails ?? Array.Empty<SocialReason>();
}
public sealed record SocialJournal
{
    public IReadOnlyList<SocialRelationship> Relationships { get; init; } = Array.Empty<SocialRelationship>();
    public IReadOnlyList<SocialEvent> RecentEvents { get; init; } = Array.Empty<SocialEvent>();
    public bool IsCrush { get; init; }
    public IReadOnlyList<string> CrushHeroIds { get; init; } = Array.Empty<string>();
}
public sealed record SetPlayerCrushRequest(string HeroId, bool IsCrush);
public sealed record PlayerCrushStatus(string HeroId, bool IsCrush, IReadOnlyList<string>? CrushHeroIds = null)
{
    public IReadOnlyList<string> CrushHeroIds { get; init; } = CrushHeroIds ?? Array.Empty<string>();
}
public sealed record PlayerCrushes(IReadOnlyList<string>? CrushHeroIds = null)
{
    public IReadOnlyList<string> CrushHeroIds { get; init; } = CrushHeroIds ?? Array.Empty<string>();
}
public sealed record HeroPair(string HeroA, string HeroB);
public enum HeroRelationType
{
    STRANGER, ACQUAINTANCE, FRIEND, CLOSE_FRIEND, SWORN_SIBLING, LOVER, SPOUSE, PARENT, CHILD, SIBLING, RIVAL, SWORN_BOND, HOSTILE, ACQUAINTED, BROTHER, SISTER, CHILDREN, FATHER, MOTHER
}
public enum HeroGender { UNKNOWN, MALE, FEMALE }
public enum NativePartnerRole { FATHER, MOTHER, CHILD, BROTHER, SISTER, SPOUSE, SWORN, LOVER }
public sealed record NativePlayerProgress(int StageCode, int Level, int Total);
public sealed record NativeSocial(
    NativePlayerProgress? PlayerProgress = null,
    IReadOnlyDictionary<string, int>? OutgoingLevels = null,
    IReadOnlyDictionary<string, IReadOnlyList<NativePartnerRole>>? RolesByPartner = null);

public static class NativeSocialCapture
{
    // Directional family/bond roles only. Numeric levels, friend tiers and hostility are not roles.
    public static IReadOnlyDictionary<string, IReadOnlyList<NativePartnerRole>> RolesFromRelations(
        IReadOnlyDictionary<string, HeroRelationType> relations, string selfId)
    {
        var roles = new Dictionary<string, IReadOnlyList<NativePartnerRole>>(StringComparer.Ordinal);
        foreach (var (partner, relation) in relations)
        {
            if (string.IsNullOrWhiteSpace(partner) || partner == selfId)
                continue;
            var role = relation switch
            {
                HeroRelationType.FATHER => NativePartnerRole.FATHER,
                HeroRelationType.MOTHER => NativePartnerRole.MOTHER,
                HeroRelationType.CHILD or HeroRelationType.CHILDREN => NativePartnerRole.CHILD,
                HeroRelationType.BROTHER => NativePartnerRole.BROTHER,
                HeroRelationType.SISTER => NativePartnerRole.SISTER,
                HeroRelationType.SPOUSE => NativePartnerRole.SPOUSE,
                HeroRelationType.SWORN_BOND or HeroRelationType.SWORN_SIBLING => NativePartnerRole.SWORN,
                HeroRelationType.LOVER => NativePartnerRole.LOVER,
                _ => (NativePartnerRole?)null,
            };
            if (role.HasValue)
                roles[partner] = new[] { role.Value };
        }
        return roles;
    }
}
public enum NotificationImportance { MIN, LOW, DEFAULT, HIGH }

public sealed record HeroStats(int Leadership = 50, int Valor = 50, int Intelligence = 50, int Politics = 50, int Charm = 50, int Will = 50);
public sealed record HeroSnapshot
{
    public string HeroId { get; init; } = "";
    public string Name { get; init; } = "";
    public string? FactionId { get; init; }
    public string? CityId { get; init; }
    public string? ProvinceId { get; init; }
    public RelationMetrics NativePlayerMetrics { get; init; } = new();
    public HeroRelationType PlayerRelation { get; init; }
    public HeroGender Gender { get; init; }
    public int? Age { get; init; }
    public IReadOnlyList<string> Traits { get; init; } = Array.Empty<string>();
    public HeroStats Stats { get; init; } = new();
    public bool IsCivil { get; init; }
    public int Merit { get; init; }
    public IReadOnlyDictionary<string, HeroRelationType> NativeRelations { get; init; } = new Dictionary<string, HeroRelationType>();
    public IReadOnlyDictionary<string, int> HistoricalAffinity { get; init; } = new Dictionary<string, int>();
    public bool IsPlayerCrush { get; init; }
    public NativeSocial? NativeSocial { get; init; }
}

public abstract record BridgeEvent;
public sealed record DayTick(GameDate Date, IReadOnlyList<HeroSnapshot> Heroes) : BridgeEvent
{
    public IReadOnlyDictionary<string, string>? PartnerNames { get; init; }
}
public sealed record BattleEnded(GameDate Date, string? CityId, string CityName, bool Won, IReadOnlyList<string> ParticipantIds) : BridgeEvent;
public sealed record PlayerDecision(string CommandId, int ChoiceIndex, GameDate? Date = null) : BridgeEvent;
public sealed record EventBatch(string CampaignKey, IReadOnlyList<BridgeEvent> Events, long? SessionEpoch = null, long? BatchSequence = null, int SchemaVersion = 1);
public sealed record EventAck(int ProcessedEvents, int QueuedCommands, bool Accepted = true);

public sealed record LocalizedParam(
    string Type, string? Value = null, string? HeroId = null, string? CityId = null,
    string? FactionId = null, string? FallbackName = null);

public sealed record LocalizedText
{
    public string TemplateKey { get; init; } = "";
    public IReadOnlyDictionary<string, LocalizedParam> Params { get; init; } = new Dictionary<string, LocalizedParam>();
    public string? FallbackText { get; init; }
}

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
public sealed record SetRelation(string CommandId, HeroPair Pair, HeroRelationType RelationType) : ServerCommand(CommandId);
public sealed record ShowNotification(
    string CommandId, LocalizedText Title, LocalizedText Message, NotificationImportance Importance = NotificationImportance.DEFAULT,
    string? SubjectHeroId = null) : ServerCommand(CommandId);
public sealed record PromptPlayerChoice(
    string CommandId, LocalizedText Title, LocalizedText Description, IReadOnlyList<LocalizedText> Choices) : ServerCommand(CommandId);
public sealed record UnknownCommand(string CommandId, string Type, JsonElement Payload) : ServerCommand(CommandId);
public sealed record CommandBatch(string CampaignKey, IReadOnlyList<ServerCommand> Commands, int SchemaVersion = 1);
public sealed record CommandAck(
    string CampaignKey, IReadOnlyList<string> CommandIds, long? SessionEpoch = null, int? AppliedGameDay = null, int SchemaVersion = 1);

public static class WireJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters =
        {
            new JsonStringEnumConverter(allowIntegerValues: false),
            new EventConverter(),
            new CommandConverter(),
        },
    };

    private abstract class DiscriminatorConverter<T> : JsonConverter<T>
    {
        protected abstract T Read(string type, JsonElement payload, JsonSerializerOptions options);
        protected abstract string Discriminator(T value);

        public sealed override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var payload = document.RootElement;
            if (!payload.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String)
                throw new JsonException("Missing type discriminator.");
            return Read(type.GetString()!, payload, options);
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            var payload = JsonSerializer.SerializeToElement(value, value!.GetType(), options);
            writer.WriteStartObject();
            writer.WriteString("type", Discriminator(value));
            foreach (var property in payload.EnumerateObject())
                property.WriteTo(writer);
            writer.WriteEndObject();
        }
    }

    private sealed class EventConverter : DiscriminatorConverter<BridgeEvent>
    {
        protected override BridgeEvent Read(string type, JsonElement payload, JsonSerializerOptions options) => type switch
        {
            "day_tick" => payload.Deserialize<DayTick>(options)!,
            "battle_ended" => payload.Deserialize<BattleEnded>(options)!,
            "player_decision" => payload.Deserialize<PlayerDecision>(options)!,
            _ => throw new JsonException($"Unknown bridge event {type}."),
        };

        protected override string Discriminator(BridgeEvent value) => value switch
        {
            DayTick => "day_tick",
            BattleEnded => "battle_ended",
            PlayerDecision => "player_decision",
            _ => throw new JsonException($"Unknown bridge event {value.GetType().Name}."),
        };
    }

    private sealed class CommandConverter : DiscriminatorConverter<ServerCommand>
    {
        protected override ServerCommand Read(string type, JsonElement payload, JsonSerializerOptions options) => type switch
        {
            "adjust_relation_metrics" => payload.Deserialize<AdjustRelationMetrics>(options)!,
            "set_relation" => payload.Deserialize<SetRelation>(options)!,
            "show_notification" => payload.Deserialize<ShowNotification>(options)!,
            "prompt_player_choice" => payload.Deserialize<PromptPlayerChoice>(options)!,
            _ => new UnknownCommand(payload.GetProperty("commandId").GetString()!, type, payload.Clone()),
        };

        protected override string Discriminator(ServerCommand value) => value switch
        {
            AdjustRelationMetrics => "adjust_relation_metrics",
            SetRelation => "set_relation",
            ShowNotification => "show_notification",
            PromptPlayerChoice => "prompt_player_choice",
            _ => throw new JsonException($"Unknown command {value.GetType().Name}."),
        };

        public override void Write(Utf8JsonWriter writer, ServerCommand value, JsonSerializerOptions options)
        {
            if (value is UnknownCommand unknown)
                unknown.Payload.WriteTo(writer);
            else
                base.Write(writer, value, options);
        }
    }
}
