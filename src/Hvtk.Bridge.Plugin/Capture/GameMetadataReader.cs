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
            var relations = new Dictionary<string, SpecialRelationType>(hero.Relations, StringComparer.Ordinal);
            var familyRoles = hero.FamilyRoles?.ToDictionary(
                pair => pair.Key, pair => pair.Value.ToList(), StringComparer.Ordinal);
            // Sibling roles come from the raw "family" field, not the
            // single-label relations map a later field may have overwritten.
            foreach (var partner in hero.FamilySiblingIds)
            {
                switch (metadata.Heroes.GetValueOrDefault(partner)?.Gender)
                {
                    case HeroGender.MALE:
                        relations.TryAdd(partner, SpecialRelationType.BROTHER);
                        if (familyRoles != null) AddFamilyRole(familyRoles, partner, FamilyRole.BROTHER);
                        break;
                    case HeroGender.FEMALE:
                        relations.TryAdd(partner, SpecialRelationType.SISTER);
                        if (familyRoles != null) AddFamilyRole(familyRoles, partner, FamilyRole.SISTER);
                        break;
                    default:
                        if (familyRoles != null)
                        {
                            log($"Unresolved sibling '{partner}' for hero '{id}'. Family roles unavailable.");
                            familyRoles = null;
                        }
                        break;
                }
            }
            metadata.Heroes[id] = hero with
            {
                Relations = relations,
                FamilyRoles = familyRoles?.ToDictionary(pair => pair.Key,
                    pair => (IReadOnlyList<FamilyRole>)pair.Value.ToArray(), StringComparer.Ordinal),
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

        // Read GentryInfo.json best-effort: key clan membership as "{clanId}:{surname}" and emit only
        // buckets with >= 2 same-surname members (enforcing sameClan && sameSurname automatically).
        var heroClans = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        ReadRows("GentryInfo.json", row =>
        {
            var clanId = ReadString(row, "id").Trim();
            if (clanId.Length == 0)
                return;
            var bySurname = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var entry in ReadString(row, "member").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var memberId = entry.Split('/', 2)[0].Trim();
                if (memberId.Length == 0 || !metadata.Heroes.TryGetValue(memberId, out var member))
                    continue;
                var surname = member.Surname.Trim();
                if (surname.Length == 0)
                    continue;
                if (!bySurname.TryGetValue(surname, out var bucket))
                    bySurname[surname] = bucket = new List<string>();
                if (!bucket.Contains(memberId))
                    bucket.Add(memberId);
            }
            foreach (var (surname, members) in bySurname)
            {
                if (members.Count < 2)
                    continue;
                var key = $"{clanId}:{surname}";
                foreach (var memberId in members)
                {
                    if (!heroClans.TryGetValue(memberId, out var set))
                        heroClans[memberId] = set = new SortedSet<string>(StringComparer.Ordinal);
                    set.Add(key);
                }
            }
        }, optional: true);
        foreach (var (heroId, clans) in heroClans)
        {
            if (metadata.Heroes.TryGetValue(heroId, out var hero))
                metadata.Heroes[heroId] = hero with { ClanIds = clans.ToArray() };
        }
        return metadata;

        void ReadRows(string name, Action<JsonElement> parse, bool optional = false)
        {
            var filePath = Path.Combine(path, name);
            if (optional && !File.Exists(filePath))
                return;
            try
            {
                using var stream = File.OpenRead(filePath);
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
        var relations = new Dictionary<string, SpecialRelationType>(StringComparer.Ordinal);
        var familyRoles = new Dictionary<string, List<FamilyRole>>(StringComparer.Ordinal);
        var familySiblingIds = new List<string>();
        var complete = true;
        AddRelationships("family", null);
        AddRelationships("father", SpecialRelationType.FATHER);
        AddRelationships("mother", SpecialRelationType.MOTHER);
        AddRelationships("children", SpecialRelationType.CHILD);
        AddRelationships("brother", SpecialRelationType.SWORN_BOND);
        AddRelationships("couple", SpecialRelationType.SPOUSE);
        // Unlike the single-label legacy map, family roles keep every role a
        // partner holds toward this hero. The "family" field stays unresolved
        // here; Read() turns it into BROTHER/SISTER once genders are known.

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
        var surname = ReadString(row, "surname").Trim();
        return new HeroMetadata(
            surname + ReadString(row, "name"),
            ReadInt(row, "birth", 0), gender, stats, ReadInt(row, "type", -1) == 0, relations, historical,
            complete ? familyRoles.ToDictionary(pair => pair.Key,
                pair => (IReadOnlyList<FamilyRole>)pair.Value.ToArray(), StringComparer.Ordinal) : null,
            familySiblingIds,
            Surname: surname);

        void AddRelationships(string field, SpecialRelationType? relation)
        {
            var family = field is "family" or "father" or "mother" or "children";
            if (!row.TryGetProperty(field, out var value) || value.ValueKind != JsonValueKind.String)
            {
                if (family)
                {
                    complete = false;
                    log($"Malformed relationship field '{field}' for hero '{heroId}': expected string, found {value.ValueKind}.");
                }
                return;
            }
            foreach (var entry in value.GetString()!.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var id = entry.Split('/', 2)[0].Trim();
                if (id.Length == 0 || id == heroId)
                {
                    if (family)
                        complete = false;
                    log($"Malformed relationship entry '{entry}' in field '{field}' for hero '{heroId}'; entry ignored.");
                    continue;
                }
                if (relation is { } role)
                    relations[id] = role;
                switch (relation)
                {
                    case null: familySiblingIds.Add(id); break;
                    case SpecialRelationType.FATHER: AddFamilyRole(familyRoles, id, FamilyRole.FATHER); break;
                    case SpecialRelationType.MOTHER: AddFamilyRole(familyRoles, id, FamilyRole.MOTHER); break;
                    case SpecialRelationType.CHILD: AddFamilyRole(familyRoles, id, FamilyRole.CHILD); break;
                }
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
