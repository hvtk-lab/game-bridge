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
                metadata.Heroes[id] = ParseHero(row, log);
        });
        // Family rows can reference heroes later in the file. Resolve their gender once after loading.
        foreach (var (id, hero) in metadata.Heroes)
        {
            var relations = new Dictionary<string, HeroRelationType>(hero.Relations, StringComparer.Ordinal);
            var familyRoles = hero.FamilyRoles.ToDictionary(
                pair => pair.Key, pair => pair.Value.ToList(), StringComparer.Ordinal);
            foreach (var (partner, relation) in hero.Relations)
            {
                if (relation != HeroRelationType.SIBLING)
                    continue;
                switch (metadata.Heroes.GetValueOrDefault(partner)?.Gender)
                {
                    case HeroGender.MALE:
                        relations[partner] = HeroRelationType.BROTHER;
                        break;
                    case HeroGender.FEMALE:
                        relations[partner] = HeroRelationType.SISTER;
                        break;
                    default: relations.Remove(partner); break;
                }
            }
            // Sibling roles come from the raw "family" field, not the
            // single-label relations map a later field may have overwritten.
            foreach (var partner in hero.FamilySiblingIds)
            {
                switch (metadata.Heroes.GetValueOrDefault(partner)?.Gender)
                {
                    case HeroGender.MALE: AddFamilyRole(familyRoles, partner, FamilyRole.BROTHER); break;
                    case HeroGender.FEMALE: AddFamilyRole(familyRoles, partner, FamilyRole.SISTER); break;
                }
            }
            metadata.Heroes[id] = hero with
            {
                Relations = relations,
                FamilyRoles = familyRoles
                    .Where(pair => pair.Value.Count != 0)
                    .ToDictionary(pair => pair.Key, pair => (IReadOnlyList<FamilyRole>)pair.Value.ToArray(), StringComparer.Ordinal),
            };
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

    private static HeroMetadata ParseHero(JsonElement row, Action<string> log)
    {
        var heroId = ReadString(row, "id");
        var relations = new Dictionary<string, HeroRelationType>(StringComparer.Ordinal);
        var familyRoles = new Dictionary<string, List<FamilyRole>>(StringComparer.Ordinal);
        var familySiblingIds = new List<string>();
        AddRelationships("family", HeroRelationType.SIBLING);
        AddRelationships("father", HeroRelationType.FATHER);
        AddRelationships("mother", HeroRelationType.MOTHER);
        AddRelationships("children", HeroRelationType.CHILDREN);
        AddRelationships("brother", HeroRelationType.SWORN_BOND);
        AddRelationships("couple", HeroRelationType.SPOUSE);
        // Unlike the single-label legacy map, family roles keep every role a
        // partner holds toward this hero. The "family" field stays unresolved
        // here; Read() turns it into BROTHER/SISTER once genders are known.
        AddFamilyRoles("father", FamilyRole.FATHER);
        AddFamilyRoles("mother", FamilyRole.MOTHER);
        AddFamilyRoles("children", FamilyRole.CHILD);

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
            ReadInt(row, "birth", 0), gender, stats, ReadInt(row, "type", -1) == 0, relations, historical,
            familyRoles.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<FamilyRole>)pair.Value.ToArray(), StringComparer.Ordinal),
            familySiblingIds);

        // Scenario metadata is not runtime truth: malformed fields and
        // entries are logged and skipped, never silently read as "no
        // family". A missing or empty field simply contributes no entries.
        string ReadRelationshipField(string field)
        {
            if (!row.TryGetProperty(field, out var value) || value.ValueKind == JsonValueKind.Null)
                return "";
            if (value.ValueKind != JsonValueKind.String)
            {
                log($"Malformed relationship field '{field}' for hero '{heroId}': " +
                    $"expected string, found {value.ValueKind}; field ignored.");
                return "";
            }
            return value.GetString() ?? "";
        }

        void AddRelationships(string field, HeroRelationType relation)
        {
            foreach (var entry in ReadRelationshipField(field).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var id = entry.Split('/', 2)[0].Trim();
                if (id.Length != 0)
                {
                    relations[id] = relation;
                    if (relation == HeroRelationType.SIBLING && !familySiblingIds.Contains(id))
                        familySiblingIds.Add(id);
                }
                else
                    log($"Malformed relationship entry '{entry}' in field '{field}' for hero '{heroId}'; entry ignored.");
            }
        }

        void AddFamilyRoles(string field, FamilyRole role)
        {
            foreach (var entry in ReadRelationshipField(field).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var id = entry.Split('/', 2)[0].Trim();
                if (id.Length != 0)
                    AddFamilyRole(familyRoles, id, role);
            }
        }
    }

    private static void AddFamilyRole(Dictionary<string, List<FamilyRole>> roles, string partner, FamilyRole role)
    {
        if (!roles.TryGetValue(partner, out var held))
            roles[partner] = held = new List<FamilyRole>();
        if (!held.Contains(role))
            held.Add(role);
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
