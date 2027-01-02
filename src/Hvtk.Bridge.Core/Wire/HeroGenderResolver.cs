namespace Hvtk.Bridge.Wire;

/// <summary>
/// Pure UI-only gender resolver (M2 F3, D17/D8).
///
/// Merges known runtime genders with verified historical metadata for confirmed, non-conflicting
/// identity replacements (<see cref="HeroIdentityNormalizer.FindConflictingEndpoints"/>), plus
/// exact-ID metadata for deceased or off-roster heroes. Never overwrites a known runtime gender,
/// never uses quarantined/conflicting aliases, never guesses from names, and never infers
/// <see cref="HeroGender.MALE"/> from <see cref="HeroGender.UNKNOWN"/>.
/// </summary>
public static class HeroGenderResolver
{
    public static Dictionary<string, HeroGender> ResolveUiGenders(
        IReadOnlyDictionary<string, HeroGender>? runtimeGenders,
        Func<string, HeroGender?> readMetadataGender,
        NativeHeroIdentitySnapshot? identities,
        IReadOnlySet<string>? activeHeroIds = null,
        IEnumerable<string>? additionalHeroIds = null)
    {
        var resolved = new Dictionary<string, HeroGender>(StringComparer.Ordinal);
        if (runtimeGenders != null)
        {
            foreach (var (id, gender) in runtimeGenders)
            {
                if (!string.IsNullOrWhiteSpace(id) && gender is HeroGender.MALE or HeroGender.FEMALE)
                    resolved[id] = gender;
            }
        }

        if (identities != null && identities.Replacements.Count > 0)
        {
            var conflicts = HeroIdentityNormalizer.FindConflictingEndpoints(identities, activeHeroIds);
            foreach (var (historicalId, runtimeId) in identities.Replacements)
            {
                if (conflicts.Contains(historicalId) || conflicts.Contains(runtimeId))
                    continue;
                if (resolved.ContainsKey(runtimeId))
                    continue;
                var historicalGender = readMetadataGender(historicalId);
                if (historicalGender is HeroGender.MALE or HeroGender.FEMALE)
                    resolved[runtimeId] = historicalGender.Value;
            }
        }

        if (additionalHeroIds != null)
        {
            foreach (var rawId in additionalHeroIds)
            {
                if (string.IsNullOrWhiteSpace(rawId) || resolved.ContainsKey(rawId))
                    continue;
                var metaGender = readMetadataGender(rawId);
                if (metaGender is HeroGender.MALE or HeroGender.FEMALE)
                    resolved[rawId] = metaGender.Value;
            }
        }

        return resolved;
    }
}
