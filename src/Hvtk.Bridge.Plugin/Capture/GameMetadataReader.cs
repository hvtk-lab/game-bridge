using System.Globalization;
using System.Text.Json;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

internal static class GameMetadataReader
{
    public static GameMetadata Read(string root, Action<string> log)
    {
        var path = Path.Combine(root, "ThreeKingdom_Data", "StreamingAssets", "Json");
        var metadata = new GameMetadata();
        ReadRows("Hero.json", row =>
        {
            var id = ReadString(row, "id");
            if (id.Length != 0)
                metadata.Heroes[id] = ParseHero(row);
        });
        // Family rows can reference heroes later in the file. Resolve their gender once after loading.
        foreach (var (id, hero) in metadata.Heroes)
        {
            if (!hero.Relations.Values.Contains(HeroRelationType.SIBLING))
                continue;
            var relations = new Dictionary<string, HeroRelationType>(hero.Relations, StringComparer.Ordinal);
            foreach (var (partner, relation) in hero.Relations)
            {
                if (relation != HeroRelationType.SIBLING)
                    continue;
                switch (metadata.Heroes.GetValueOrDefault(partner)?.Gender)
                {
                    case HeroGender.MALE: relations[partner] = HeroRelationType.BROTHER; break;
                    case HeroGender.FEMALE: relations[partner] = HeroRelationType.SISTER; break;
                    default: relations.Remove(partner); break;
                }
            }
            metadata.Heroes[id] = hero with { Relations = relations };
        }
        ReadRows("Ci_City.json", row =>
        {
            var id = ReadString(row, "id");
            var province = ReadString(row, "regionEn");
            if (province.Length == 0)
                province = ReadString(row, "region");
            if (id.Length != 0 && province.Length != 0)
                metadata.Provinces[id] = province;
        });
        return metadata;

        void ReadRows(string name, Action<JsonElement> parse)
        {
            try
            {
                using var stream = File.OpenRead(Path.Combine(path, name));
                using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowTrailingCommas = true });
                foreach (var row in document.RootElement.EnumerateArray())
                    parse(row);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
            {
                log($"Could not read local {name}: {ex.Message}");
            }
        }
    }

    private static HeroMetadata ParseHero(JsonElement row)
    {
        var relations = new Dictionary<string, HeroRelationType>(StringComparer.Ordinal);
        AddRelationships("family", HeroRelationType.SIBLING);
        AddRelationships("father", HeroRelationType.FATHER);
        AddRelationships("mother", HeroRelationType.MOTHER);
        AddRelationships("children", HeroRelationType.CHILDREN);
        AddRelationships("brother", HeroRelationType.SWORN_BOND);
        AddRelationships("couple", HeroRelationType.SPOUSE);

        var historical = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in ReadString(row, "otherRelationship").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = entry.Split('/', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0].Length != 0 && int.TryParse(pair[1], out var code))
                historical[pair[0]] = code;
        }

        var stats = new HeroStats(
            Math.Max(0, ReadInt(row, "rule", 50)),
            Math.Max(0, ReadInt(row, "force", 50)),
            Math.Max(0, ReadInt(row, "wise", 50)),
            Math.Max(0, ReadInt(row, "politics", 50)),
            Math.Max(0, ReadInt(row, "charm", 50)),
            Math.Max(0, ReadInt(row, "will", 50)));
        var gender = ReadInt(row, "gender", -1) switch { 0 => HeroGender.MALE, 1 => HeroGender.FEMALE, _ => HeroGender.UNKNOWN };
        return new HeroMetadata(
            ReadString(row, "surname") + ReadString(row, "name"),
            ReadInt(row, "birth", 0), gender, stats, ReadInt(row, "type", -1) == 0, relations, historical);

        void AddRelationships(string field, HeroRelationType relation)
        {
            foreach (var entry in ReadString(row, field).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var id = entry.Split('/', 2)[0].Trim();
                if (id.Length != 0)
                    relations[id] = relation;
            }
        }
    }

    private static string ReadString(JsonElement row, string field) =>
        row.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "" : "";

    private static int ReadInt(JsonElement row, string field, int fallback)
    {
        if (!row.TryGetProperty(field, out var value))
            return fallback;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            return number;
        return int.TryParse(ReadString(row, field), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)
            ? number : fallback;
    }
}
