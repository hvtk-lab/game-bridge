using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hvtk.Bridge.Wire;

public static class WireJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters =
        {
            new LookupFactCodeConverter(),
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
            "revoke_relation" => payload.Deserialize<RevokeRelation>(options)!,
            "show_notification" => payload.Deserialize<ShowNotification>(options)!,
            "prompt_player_choice" => payload.Deserialize<PromptPlayerChoice>(options)!,
            _ => new UnknownCommand(payload.GetProperty("commandId").GetString()!, type, payload.Clone()),
        };

        protected override string Discriminator(ServerCommand value) => value switch
        {
            AdjustRelationMetrics => "adjust_relation_metrics",
            SetRelation => "set_relation",
            RevokeRelation => "revoke_relation",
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

internal sealed class UpperSnakeCaseNamingPolicy : JsonNamingPolicy
{
    public static UpperSnakeCaseNamingPolicy Instance { get; } = new();

    public override string ConvertName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        var sb = new System.Text.StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (i > 0 && char.IsUpper(ch))
                sb.Append('_');
            sb.Append(char.ToUpperInvariant(ch));
        }
        return sb.ToString();
    }
}

internal sealed class LookupFactCodeConverter : JsonConverter<LookupFactCode>
{
    private static readonly Dictionary<string, LookupFactCode> FromWire;
    private static readonly Dictionary<LookupFactCode, string> ToWire;

    static LookupFactCodeConverter()
    {
        var values = Enum.GetValues<LookupFactCode>();
        FromWire = new Dictionary<string, LookupFactCode>(values.Length, StringComparer.Ordinal);
        ToWire = new Dictionary<LookupFactCode, string>(values.Length);
        foreach (var value in values)
        {
            var wire = UpperSnakeCaseNamingPolicy.Instance.ConvertName(value.ToString());
            FromWire[wire] = value;
            ToWire[value] = wire;
        }
    }

    public override LookupFactCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String &&
            reader.GetString() is { } text &&
            FromWire.TryGetValue(text, out var value))
            return value;
        throw new JsonException($"Invalid LookupFactCode value.");
    }

    public override void Write(Utf8JsonWriter writer, LookupFactCode value, JsonSerializerOptions options) =>
        writer.WriteStringValue(ToWire[value]);
}
