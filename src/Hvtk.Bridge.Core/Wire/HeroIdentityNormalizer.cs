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
}
