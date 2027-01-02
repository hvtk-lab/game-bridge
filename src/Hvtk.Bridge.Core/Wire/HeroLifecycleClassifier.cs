namespace Hvtk.Bridge.Wire;

public sealed record HeroDeathClassification(
    IReadOnlyList<string> DeceasedHeroIds,
    IReadOnlyList<string> PreBirthDeathHeroIds);

/// <summary>
/// Pure pre-birth native Death classifier (M2 F2a, D16/D21–D25, L04).
///
/// Separates raw native <c>Death</c> records into two disjoint sorted sets:
/// <list type="bullet">
/// <item><description><see cref="HeroDeathClassification.PreBirthDeathHeroIds"/>: non-active dead records with resolved <c>birthYear &gt; gameYear</c>.</description></item>
/// <item><description><see cref="HeroDeathClassification.DeceasedHeroIds"/>: remaining non-active dead records (birthYear &lt;= gameYear or unknown).</description></item>
/// </list>
/// Prefers positive native birth year over positive exact-ID metadata fallback, warns on source conflicts,
/// excludes active hero IDs from both sets, and returns <see langword="null"/> on unavailable roster reads.
/// </summary>
public static class HeroLifecycleClassifier
{
    public static int? ResolveBirthYear(
        string heroId,
        int? nativeBirthYear,
        int? metadataBirthYear,
        Action<string>? warn = null)
    {
        var hasNative = nativeBirthYear is > 0;
        var hasMetadata = metadataBirthYear is > 0;
        if (hasNative && hasMetadata && nativeBirthYear!.Value != metadataBirthYear!.Value)
        {
            warn?.Invoke(
                $"Hero '{heroId}' birth year mismatch: native={nativeBirthYear.Value}, metadata={metadataBirthYear.Value}; preferring native.");
        }
        if (hasNative)
            return nativeBirthYear!.Value;
        if (hasMetadata)
            return metadataBirthYear!.Value;
        return null;
    }

    public static bool IsPreBirthDeath(
        string heroId,
        int gameYear,
        int? nativeBirthYear,
        int? metadataBirthYear,
        Action<string>? warn = null)
    {
        var birthYear = ResolveBirthYear(heroId, nativeBirthYear, metadataBirthYear, warn);
        return birthYear.HasValue && birthYear.Value > gameYear;
    }

    public static HeroDeathClassification? Classify(
        int gameYear,
        Func<IEnumerable<string>?> readRosterIds,
        Func<string, bool> isDead,
        Func<string, int?> readNativeBirthYear,
        Func<string, int?> readMetadataBirthYear,
        IReadOnlySet<string>? activeHeroIds = null,
        Action<string>? warn = null)
    {
        try
        {
            var rawIds = readRosterIds();
            if (rawIds == null)
                return null;

            var deceased = new SortedSet<string>(StringComparer.Ordinal);
            var preBirth = new SortedSet<string>(StringComparer.Ordinal);

            foreach (var rawId in rawIds)
            {
                if (string.IsNullOrWhiteSpace(rawId))
                    continue;
                var id = rawId.Trim();
                if (activeHeroIds != null && activeHeroIds.Contains(id))
                    continue;
                if (!isDead(id))
                    continue;

                if (IsPreBirthDeath(id, gameYear, readNativeBirthYear(id), readMetadataBirthYear(id), warn))
                    preBirth.Add(id);
                else
                    deceased.Add(id);
            }

            return new HeroDeathClassification(deceased.ToList(), preBirth.ToList());
        }
        catch (Exception ex)
        {
            warn?.Invoke($"Native death classification failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }
}
