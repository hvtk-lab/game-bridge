using System.Globalization;
using System.Security.Cryptography;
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
            var siblings = hero.ScenarioFamily.Siblings == null
                ? null : new SortedDictionary<string, SiblingRole>(StringComparer.Ordinal);
            // Sibling roles come from the raw "family" field, not the
            // single-label relations map a later field may have overwritten.
            foreach (var partner in hero.FamilySiblingIds)
            {
                switch (metadata.Heroes.GetValueOrDefault(partner)?.Gender)
                {
                    case HeroGender.MALE:
                        if (siblings != null) siblings[partner] = SiblingRole.BROTHER;
                        relations.TryAdd(partner, SpecialRelationType.BROTHER);
                        if (familyRoles != null) AddFamilyRole(familyRoles, partner, FamilyRole.BROTHER);
                        break;
                    case HeroGender.FEMALE:
                        if (siblings != null) siblings[partner] = SiblingRole.SISTER;
                        relations.TryAdd(partner, SpecialRelationType.SISTER);
                        if (familyRoles != null) AddFamilyRole(familyRoles, partner, FamilyRole.SISTER);
                        break;
                    default:
                        if (siblings != null) siblings[partner] = SiblingRole.SIBLING;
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
                ScenarioFamily = hero.ScenarioFamily with { Siblings = siblings },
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
        var gentryPath = Path.Combine(path, "GentryInfo.json");
        var gentryParsed = false;
        if (File.Exists(gentryPath))
        {
            gentryParsed = true;
            ReadRows("GentryInfo.json", row =>
            {
                if (row.ValueKind != JsonValueKind.Object ||
                    !row.TryGetProperty("id", out var idProp) ||
                    idProp.ValueKind != JsonValueKind.String)
                {
                    log("GentryInfo.json row is missing a valid string 'id'; marking scenario clans unavailable.");
                    gentryParsed = false;
                    return;
                }
                var id = idProp.GetString()?.Trim() ?? "";
                if (id.Length == 0)
                {
                    log("GentryInfo.json row has blank 'id'; marking scenario clans unavailable.");
                    gentryParsed = false;
                    return;
                }
                string[]? memberIds = null;
                if (row.TryGetProperty("member", out var memberProp) && memberProp.ValueKind == JsonValueKind.String)
                {
                    var members = new SortedSet<string>(StringComparer.Ordinal);
                    foreach (var entry in (memberProp.GetString() ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var trimmed = entry.Trim();
                        if (trimmed.Length != 0) members.Add(trimmed);
                    }
                    memberIds = members.ToArray();
                }
                else
                {
                    log($"GentryInfo.json clan '{id}' has missing or non-string 'member'; leaving membership unavailable.");
                }
                // Static catalogue does not establish live headship; leave HeadHeroId null.
                metadata.ScenarioClans[id] = new NativeClanSnapshot(HeadHeroId: null, MemberHeroIds: memberIds);
            }, onError: () => gentryParsed = false);
        }
        metadata.HeroCatalogueSha256 = TryHashFile(Path.Combine(path, "Hero.json"), log);
        metadata.StoryHeroCatalogueSha256 = TryHashFile(Path.Combine(path, "GameStoryHero.json"), log);
        metadata.GentryCatalogueSha256 = TryHashFile(gentryPath, log);
        metadata.ScenarioClansComplete = gentryParsed;
        return metadata;

        void ReadRows(string name, Action<JsonElement> parse, Action? onError = null)
        {
            var filePath = Path.Combine(path, name);
            try
            {
                using var stream = File.OpenRead(filePath);
                using var document = ParseJsonDocument(stream);
                foreach (var row in document.RootElement.EnumerateArray())
                    parse(row);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
            {
                onError?.Invoke();
                log($"Could not read local {name}: {ex.Message}");
            }
        }
    }

    private static JsonDocument ParseJsonDocument(Stream stream)
    {
        var options = new JsonDocumentOptions { AllowTrailingCommas = true };
        try
        {
            return JsonDocument.Parse(stream, options);
        }
        catch (JsonException)
        {
            stream.Position = 0;
            using var reader = new StreamReader(stream, leaveOpen: true);
            var sanitized = EscapeControlCharsInJsonStrings(reader.ReadToEnd());
            return JsonDocument.Parse(sanitized, options);
        }
    }

    private static string EscapeControlCharsInJsonStrings(string raw)
    {
        var sb = new System.Text.StringBuilder(raw.Length + 32);
        var inString = false;
        var escaped = false;
        foreach (var ch in raw)
        {
            if (inString)
            {
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                }
                else if (ch == '\\')
                {
                    sb.Append(ch);
                    escaped = true;
                }
                else if (ch == '"')
                {
                    sb.Append(ch);
                    inString = false;
                }
                else if (ch < 0x20)
                {
                    sb.Append(ch switch
                    {
                        '\t' => "\\t",
                        '\r' => "\\r",
                        '\n' => "\\n",
                        _ => $"\\u{(int)ch:x4}",
                    });
                }
                else
                {
                    sb.Append(ch);
                }
            }
            else
            {
                sb.Append(ch);
                if (ch == '"')
                    inString = true;
            }
        }
        return sb.ToString();
    }

    private static HeroMetadata ParseHero(JsonElement row, Action<string> log)
    {
        var heroId = ReadString(row, "id");
        var relations = new Dictionary<string, SpecialRelationType>(StringComparer.Ordinal);
        var familyRoles = new Dictionary<string, List<FamilyRole>>(StringComparer.Ordinal);
        var familySiblingIds = new List<string>();
        var siblings = AddRelationships("family", null);
        var fathers = AddRelationships("father", SpecialRelationType.FATHER);
        var mothers = AddRelationships("mother", SpecialRelationType.MOTHER);
        var children = AddRelationships("children", SpecialRelationType.CHILD);
        var complete = siblings != null && fathers != null && mothers != null && children != null;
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
        return new HeroMetadata(
            ReadString(row, "surname") + ReadString(row, "name"),
            ReadInt(row, "birth", 0), gender, stats, ReadInt(row, "type", -1) == 0, relations, historical,
            complete ? familyRoles.ToDictionary(pair => pair.Key,
                pair => (IReadOnlyList<FamilyRole>)pair.Value.ToArray(), StringComparer.Ordinal) : null,
            familySiblingIds,
            new NativeFamilySnapshot(fathers, mothers, children,
                siblings?.ToDictionary(id => id, _ => SiblingRole.SIBLING, StringComparer.Ordinal)));

        string[]? AddRelationships(string field, SpecialRelationType? relation)
        {
            var family = field is "family" or "father" or "mother" or "children";
            if (!row.TryGetProperty(field, out var value) || value.ValueKind != JsonValueKind.String)
            {
                if (family)
                {
                    log($"Malformed relationship field '{field}' for hero '{heroId}': expected string, found {value.ValueKind}.");
                }
                return null;
            }
            var targets = new SortedSet<string>(StringComparer.Ordinal);
            var valid = true;
            foreach (var entry in value.GetString()!.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var id = entry.Split('/', 2)[0].Trim();
                if (id.Length == 0 || id == heroId)
                {
                    valid = false;
                    log($"Malformed relationship entry '{entry}' in field '{field}' for hero '{heroId}'; entry ignored.");
                    continue;
                }
                targets.Add(id);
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
            return valid ? targets.ToArray() : null;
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

    private static string? TryHashFile(string filePath, Action<string> log)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;
            using var stream = File.OpenRead(filePath);
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"Could not hash local {Path.GetFileName(filePath)}: {ex.Message}");
            return null;
        }
    }
}
