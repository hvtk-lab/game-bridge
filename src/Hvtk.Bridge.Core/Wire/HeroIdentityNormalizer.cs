using System.Security.Cryptography;
using System.Text;

namespace Hvtk.Bridge.Wire;

/// <summary>
/// Pure read-only normalizer for native historical-to-runtime hero identity maps (<c>FDJBDOAONLG.GNHKEFIMIMC</c>).
/// Keeps unavailable (<see langword="null"/>) distinct from confirmed empty (<c>{}</c>), sorts keys stably,
/// preserves opaque string IDs (including <c>WJ0</c>), and degrades mid-read or malformed failures to
/// <see langword="null"/> without fabricating an empty snapshot.
/// </summary>
public static class HeroIdentityNormalizer
{
    public static NativeHeroIdentitySnapshot? Capture(
        Func<IEnumerable<KeyValuePair<string, string>>?> readSource,
        Action<string>? warn = null)
    {
        try
        {
            var entries = readSource();
            if (entries == null)
                return null;

            var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Value))
                {
                    warn?.Invoke("Native hero identities contained a blank key or value; treating snapshot as unavailable.");
                    return null;
                }
                if (sorted.ContainsKey(entry.Key))
                {
                    warn?.Invoke($"Native hero identities contained duplicate key '{entry.Key}'; treating snapshot as unavailable.");
                    return null;
                }
                sorted[entry.Key] = entry.Value;
            }

            return new NativeHeroIdentitySnapshot(sorted);
        }
        catch (Exception ex)
        {
            warn?.Invoke($"Native hero identities read failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Selects active hero IDs from a raw native roster source using the shared active predicate (M2 F1 R2a/R2b).
    /// Returns <see langword="null"/> on read failure instead of fabricating an empty set.
    /// </summary>
    public static HashSet<string>? SelectActiveHeroIds(
        Func<IEnumerable<string>?> readRosterIds,
        Func<string, bool> isActive,
        Action<string>? warn = null)
    {
        try
        {
            var rawIds = readRosterIds();
            if (rawIds == null)
            {
                warn?.Invoke("Live roster IDs returned null; treating active roster as unavailable.");
                return null;
            }
            var active = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in rawIds)
            {
                if (!string.IsNullOrWhiteSpace(id) && isActive(id))
                    active.Add(id);
            }
            return active;
        }
        catch (Exception ex)
        {
            warn?.Invoke($"Live active roster read failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Computes a deterministic, session-bound repair snapshot token that remains stable across day
    /// rollovers when native hero identities are unchanged, and changes immediately if identities
    /// change, disappear, become unavailable, or enter/exit a semantic conflict.
    /// </summary>
    public static string ComputeRepairSnapshotToken(
        string sessionRepairId,
        NativeHeroIdentitySnapshot? snapshot,
        IReadOnlySet<string>? activeHeroIds = null)
    {
        if (snapshot == null)
            return $"{sessionRepairId}:unavail";
        if (snapshot.Replacements.Count == 0)
            return $"{sessionRepairId}:empty";

        var conflicts = FindConflictingEndpoints(snapshot, activeHeroIds);
        var builder = new StringBuilder();
        foreach (var entry in snapshot.Replacements.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            builder.Append(entry.Key).Append('=').Append(entry.Value);
            if (conflicts.Contains(entry.Key) || conflicts.Contains(entry.Value))
                builder.Append("!Q");
            builder.Append('\n');
        }
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return $"{sessionRepairId}:{Convert.ToHexString(hash.AsSpan(0, 8)).ToLowerInvariant()}";
    }

    /// <summary>
    /// Returns all hero IDs participating in a semantic anomaly (self-map, duplicate target,
    /// chain/cycle, or both endpoints simultaneously active).
    /// </summary>
    public static HashSet<string> FindConflictingEndpoints(
        NativeHeroIdentitySnapshot? snapshot,
        IReadOnlySet<string>? activeHeroIds = null)
    {
        var conflicting = new HashSet<string>(StringComparer.Ordinal);
        if (snapshot == null || snapshot.Replacements.Count == 0)
            return conflicting;

        var historicals = new HashSet<string>(StringComparer.Ordinal);
        var runtimeCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (h, r) in snapshot.Replacements)
        {
            historicals.Add(h);
            runtimeCounts[r] = runtimeCounts.TryGetValue(r, out var count) ? count + 1 : 1;
        }

        foreach (var (h, r) in snapshot.Replacements)
        {
            var isConflict =
                string.Equals(h, r, StringComparison.Ordinal) ||
                runtimeCounts[r] > 1 ||
                runtimeCounts.ContainsKey(h) ||
                historicals.Contains(r) ||
                (activeHeroIds != null && activeHeroIds.Contains(h) && activeHeroIds.Contains(r));
            if (isConflict)
            {
                conflicting.Add(h);
                conflicting.Add(r);
            }
        }
        return conflicting;
    }
}
