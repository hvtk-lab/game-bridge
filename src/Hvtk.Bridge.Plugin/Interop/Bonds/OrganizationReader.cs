using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>
/// Isolated read-only normalization for live clans and player household retainers.
/// Any exception, partial enumeration, or malformed ID yields <c>null</c> (unavailable) for that slot only.
/// </summary>
internal static class OrganizationReader
{
    public readonly record struct RawClan(
        Func<string?> ReadId,
        Func<IEnumerable<string>?> ReadOrderedMembers);

    public static IReadOnlyDictionary<string, NativeClanSnapshot>? ReadLiveClans(Func<IEnumerable<RawClan>?> readClans)
    {
        try
        {
            var rawClans = readClans();
            if (rawClans == null) return null;
            var result = new SortedDictionary<string, NativeClanSnapshot>(StringComparer.Ordinal);
            foreach (var raw in rawClans)
            {
                var id = ReadValidId(raw.ReadId);
                if (id == null) return null;
                var ordered = ReadOrderedMembers(raw.ReadOrderedMembers);
                if (ordered == null)
                {
                    result[id] = new NativeClanSnapshot(HeadHeroId: null, MemberHeroIds: null);
                    continue;
                }
                // Index 0 is the live Clan Head (verified in native clan bindings).
                var head = ordered.Count > 0 ? ordered[0] : null;
                var members = new SortedSet<string>(ordered, StringComparer.Ordinal);
                result[id] = new NativeClanSnapshot(HeadHeroId: head, MemberHeroIds: members.ToArray());
            }
            return result;
        }
        catch (Exception) { return null; }
    }

    public static NativeHouseholdSnapshot? ReadPlayerHousehold(
        string principalHeroId,
        Func<IEnumerable<string>?> readRetainers,
        Func<IEnumerable<string>?> readBorrowedRetainers)
    {
        if (string.IsNullOrWhiteSpace(principalHeroId) || principalHeroId.Trim() != principalHeroId)
            return null;

        var retainers = ReadHeroSet(principalHeroId, readRetainers);
        var borrowed = ReadHeroSet(principalHeroId, readBorrowedRetainers);
        if (retainers == null && borrowed == null)
            return null;

        return new NativeHouseholdSnapshot(principalHeroId, retainers, borrowed);
    }

    private static string? ReadValidId(Func<string?> read)
    {
        try
        {
            var id = read();
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id) return null;
            return id;
        }
        catch (Exception) { return null; }
    }

    private static List<string>? ReadOrderedMembers(Func<IEnumerable<string>?> read)
    {
        try
        {
            var values = read();
            if (values == null) return null;
            var ordered = new List<string>();
            foreach (var id in values)
            {
                if (string.IsNullOrWhiteSpace(id) || id.Trim() != id) return null;
                ordered.Add(id);
            }
            return ordered;
        }
        catch (Exception) { return null; }
    }

    private static string[]? ReadHeroSet(string principalHeroId, Func<IEnumerable<string>?> read)
    {
        try
        {
            var values = read();
            if (values == null) return null;
            var set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in values)
            {
                if (string.IsNullOrWhiteSpace(id) || id.Trim() != id || id == principalHeroId) return null;
                set.Add(id);
            }
            return set.ToArray();
        }
        catch (Exception) { return null; }
    }
}
