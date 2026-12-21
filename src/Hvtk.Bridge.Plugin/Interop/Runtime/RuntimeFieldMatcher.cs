using System.Reflection;

namespace Hvtk.Bridge.Game.Interop.Runtime;

internal enum DiscoveryMode
{
    Metadata,
    Fallback,
    Unverified,
}

internal sealed record PropertyMatchResult(
    PropertyInfo? Property,
    DiscoveryMode Mode,
    int Score,
    int SampleCount,
    string Diagnostics,
    PropertyInfo? SecondaryProperty = null)
{
    public bool IsVerified => Property != null && Mode != DiscoveryMode.Unverified;
}

internal static class RuntimeFieldMatcher
{
    public static string FormatMode(DiscoveryMode mode) => mode switch
    {
        DiscoveryMode.Metadata => "metadata",
        DiscoveryMode.Fallback => "fallback",
        _ => "unverified",
    };

    public static PropertyMatchResult DiscoverProperty<TSample>(
        Type ownerType,
        Type propertyType,
        IReadOnlyList<TSample> metadataSamples,
        Func<PropertyInfo, TSample, bool> matchesSample,
        PropertyInfo? excluded = null,
        Func<IReadOnlyList<TSample>>? fallbackSampleProvider = null,
        Func<PropertyInfo, int, int, bool>? fallbackAccept = null,
        int minMetadataScore = 2,
        int minFallbackScore = 1,
        int maxDiagnosticsCandidates = 5,
        IReadOnlyList<TSample>? negativeSamples = null) =>
        DiscoverProperty(
            ownerType,
            new[] { propertyType },
            metadataSamples,
            matchesSample,
            excluded == null ? Array.Empty<PropertyInfo>() : new[] { excluded },
            fallbackSampleProvider,
            fallbackAccept,
            minMetadataScore,
            minFallbackScore,
            maxDiagnosticsCandidates,
            negativeSamples);

    public static PropertyMatchResult DiscoverProperty<TSample>(
        Type ownerType,
        IReadOnlyList<Type> propertyTypes,
        IReadOnlyList<TSample> metadataSamples,
        Func<PropertyInfo, TSample, bool> matchesSample,
        IReadOnlyCollection<PropertyInfo>? excluded = null,
        Func<IReadOnlyList<TSample>>? fallbackSampleProvider = null,
        Func<PropertyInfo, int, int, bool>? fallbackAccept = null,
        int minMetadataScore = 2,
        int minFallbackScore = 1,
        int maxDiagnosticsCandidates = 5,
        IReadOnlyList<TSample>? negativeSamples = null)
    {
        if (minMetadataScore < 1)
            throw new ArgumentOutOfRangeException(nameof(minMetadataScore), "Minimum metadata score must be at least 1.");
        if (minFallbackScore < 1)
            throw new ArgumentOutOfRangeException(nameof(minFallbackScore), "Minimum fallback score must be at least 1.");

        var candidates = CandidateProperties(ownerType, propertyTypes, excluded);
        if (candidates.Length == 0)
            return new PropertyMatchResult(null, DiscoveryMode.Unverified, 0, metadataSamples.Count, "no-candidates");

        var metadataDiagnostics = "";
        var bestMetadataScore = 0;
        if (metadataSamples.Count >= minMetadataScore)
        {
            var ranked = ScoreCandidates(candidates, metadataSamples, matchesSample, negativeSamples);
            metadataDiagnostics = FormatDiagnostics(ranked, maxDiagnosticsCandidates);
            bestMetadataScore = ranked[0].Score;
            if (HasUniqueWinner(ranked, minMetadataScore))
            {
                return new PropertyMatchResult(
                    ranked[0].Property,
                    DiscoveryMode.Metadata,
                    ranked[0].Score,
                    metadataSamples.Count,
                    metadataDiagnostics,
                    SecondaryOf(ranked));
            }
        }

        if (fallbackSampleProvider != null)
        {
            var fallbackSamples = fallbackSampleProvider();
            if (fallbackSamples.Count >= minFallbackScore)
            {
                var ranked = ScoreCandidates(candidates, fallbackSamples, matchesSample, negativeSamples);
                var fallbackDiagnostics = FormatDiagnostics(ranked, maxDiagnosticsCandidates);
                var diag = metadataDiagnostics.Length == 0
                    ? fallbackDiagnostics
                    : $"meta:[{metadataDiagnostics}] fallback:[{fallbackDiagnostics}]";
                if (HasUniqueWinner(ranked, minFallbackScore) &&
                    (fallbackAccept == null || fallbackAccept(ranked[0].Property, ranked[0].Score, fallbackSamples.Count)))
                {
                    return new PropertyMatchResult(
                        ranked[0].Property,
                        DiscoveryMode.Fallback,
                        ranked[0].Score,
                        fallbackSamples.Count,
                        diag,
                        SecondaryOf(ranked));
                }

                return new PropertyMatchResult(
                    null,
                    DiscoveryMode.Unverified,
                    ranked[0].Score,
                    fallbackSamples.Count,
                    diag);
            }

            return new PropertyMatchResult(
                null,
                DiscoveryMode.Unverified,
                bestMetadataScore,
                fallbackSamples.Count,
                metadataDiagnostics.Length == 0 ? "no-samples" : metadataDiagnostics);
        }

        return new PropertyMatchResult(
            null,
            DiscoveryMode.Unverified,
            bestMetadataScore,
            metadataSamples.Count,
            metadataDiagnostics.Length == 0 ? "low-samples" : metadataDiagnostics);
    }

    public static PropertyInfo[] CandidateProperties(
        Type ownerType,
        IReadOnlyList<Type> propertyTypes,
        IReadOnlyCollection<PropertyInfo>? excluded = null)
    {
        var typeSet = new HashSet<Type>(propertyTypes);
        var excludedSet = excluded is { Count: > 0 } ? new HashSet<PropertyInfo>(excluded) : null;
        return ownerType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && typeSet.Contains(p.PropertyType) && (excludedSet == null || !excludedSet.Contains(p)))
            .ToArray();
    }

    public static bool TryGetValue<T>(PropertyInfo property, object instance, out T? value)
    {
        try
        {
            if (property.GetValue(instance) is T typed)
            {
                value = typed;
                return true;
            }
        }
        catch (Exception ex) when (ex is TargetInvocationException or ArgumentException or MemberAccessException or NullReferenceException)
        {
        }
        value = default;
        return false;
    }

    private static (PropertyInfo Property, int Score, int Adjusted, bool IsDictionary)[] ScoreCandidates<TSample>(
        PropertyInfo[] candidates,
        IReadOnlyList<TSample> samples,
        Func<PropertyInfo, TSample, bool> matchesSample,
        IReadOnlyList<TSample>? negativeSamples = null)
    {
        var scored = new (PropertyInfo Property, int Score, int Adjusted, bool IsDictionary)[candidates.Length];
        for (var i = 0; i < candidates.Length; i++)
        {
            var property = candidates[i];
            var score = 0;
            for (var s = 0; s < samples.Count; s++)
            {
                if (matchesSample(property, samples[s]))
                    score++;
            }

            var falsePositives = 0;
            if (negativeSamples != null)
            {
                for (var s = 0; s < negativeSamples.Count; s++)
                {
                    if (matchesSample(property, negativeSamples[s]))
                        falsePositives++;
                }
            }

            scored[i] = (property, score, score - falsePositives, IsDictionaryType(property.PropertyType));
        }

        Array.Sort(scored, static (left, right) =>
        {
            var byAdjusted = right.Adjusted.CompareTo(left.Adjusted);
            if (byAdjusted != 0)
                return byAdjusted;
            var byScore = right.Score.CompareTo(left.Score);
            if (byScore != 0)
                return byScore;
            var byType = right.IsDictionary.CompareTo(left.IsDictionary);
            return byType != 0 ? byType : string.CompareOrdinal(left.Property.Name, right.Property.Name);
        });
        return scored;
    }

    private static bool IsDictionaryType(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition().Name.StartsWith("Dictionary", StringComparison.Ordinal);

    // The tied runner-up accepted alongside the winner when the type
    // preference broke an exact adjusted+positive tie. Callers that write
    // state (spouse bonds) mirror writes into it, since the native engine
    // may maintain/read both structures.
    private static PropertyInfo? SecondaryOf((PropertyInfo Property, int Score, int Adjusted, bool IsDictionary)[] ranked) =>
        ranked.Length > 1 &&
        ranked[0].Adjusted == ranked[1].Adjusted &&
        ranked[0].Score == ranked[1].Score &&
        ranked[0].IsDictionary != ranked[1].IsDictionary
            ? ranked[1].Property
            : null;

    private static bool HasUniqueWinner((PropertyInfo Property, int Score, int Adjusted, bool IsDictionary)[] ranked, int minScore)
    {
        if (ranked.Length == 0 || ranked[0].Score < minScore || ranked[0].Adjusted <= 0)
            return false;
        if (ranked.Length == 1)
            return true;
        if (ranked[0].Adjusted != ranked[1].Adjusted)
            return ranked[0].Adjusted > ranked[1].Adjusted;
        // Equal adjusted and positive scores: a dictionary candidate is
        // preferred over a list candidate (relation state with values,
        // like the sworn dict). Same-type ties stay unresolved.
        return ranked[0].Score == ranked[1].Score && ranked[0].IsDictionary && !ranked[1].IsDictionary;
    }

    private static string FormatDiagnostics((PropertyInfo Property, int Score, int Adjusted, bool IsDictionary)[] ranked, int maxCandidates) =>
        string.Join(", ", ranked.Take(maxCandidates).Select(c =>
            c.Adjusted == c.Score
                ? $"{c.Property.Name}={c.Score} ({c.Property.PropertyType.Name})"
                : $"{c.Property.Name}={c.Score}-{c.Score - c.Adjusted} ({c.Property.PropertyType.Name})"));
}
