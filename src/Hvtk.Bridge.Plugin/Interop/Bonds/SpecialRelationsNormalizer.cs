using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>
/// Normalizes the four native special-relation sources of one owner into the
/// single wire role per directed partner (TD-0002). Pure and read-only: it
/// never mutates native storage; the load-time auto-sweep in
/// <c>SwornBondSaveInterop</c> remains the only capture-adjacent cleanup.
///
/// Resolution per partner (`kinship > SPOUSE > BELOVED > LOVER > SWORN_BOND`):
/// - a single unambiguous native blood role wins over any mutable bond
///   (<c>SPOUSE</c>, <c>BELOVED</c>, <c>LOVER</c>, or <c>SWORN_BOND</c>) so
///   legacy saves do not drop the owner's entire map;
/// - conflicting intra-family roles (for example <c>FATHER</c> and
///   <c>BROTHER</c> for the same partner) remain unresolved;
/// - otherwise a spouse-list entry wins as <c>SPOUSE</c> (a romance-dictionary
///   entry for the same partner is the same spouse, deduplicated);
/// - otherwise a romance-dictionary entry is <c>BELOVED</c> when the native
///   stage confirms unmarried courtship (<c>GIRLFRIEND</c>), or <c>LOVER</c>
///   otherwise, only after absence from the spouse list has been verified;
/// - stale sworn membership beside a confirmed beloved, lover or spouse
///   yields to the romantic role (bridge PR #55 policy);
/// - a single remaining candidate stands as-is.
///
/// Any unavailable input or unresolved conflict fails the whole map for the
/// owner; the caller omits <c>specialRelations</c> for that tick and keeps
/// the other complete observations. No role is ever chosen by iteration
/// order.
/// </summary>
internal static class SpecialRelationsNormalizer
{
    internal sealed record Inputs(
        string OwnerId,
        IReadOnlyDictionary<string, IReadOnlyList<FamilyRole>>? FamilyRoles,
        IReadOnlySet<string>? SwornBonds,
        IReadOnlySet<string>? RomanticBonds,
        IReadOnlySet<string>? Spouses,
        IReadOnlySet<string>? BelovedPartners = null);

    public static bool TryNormalize(
        Inputs inputs,
        out IReadOnlyDictionary<string, SpecialRelationType>? result,
        out IReadOnlyList<string> diagnostics)
    {
        result = null;
        var problems = new List<string>();
        if (inputs.FamilyRoles == null)
            problems.Add($"owner {inputs.OwnerId}: family roles unavailable");
        if (inputs.SwornBonds == null)
            problems.Add($"owner {inputs.OwnerId}: sworn dictionary unavailable");
        if (inputs.RomanticBonds == null)
            problems.Add($"owner {inputs.OwnerId}: romantic dictionary unavailable");
        if (inputs.Spouses == null)
            problems.Add($"owner {inputs.OwnerId}: spouse list unavailable");
        diagnostics = problems;
        if (problems.Count != 0)
            return false;

        var family = inputs.FamilyRoles!;
        var sworn = inputs.SwornBonds!;
        var romantic = inputs.RomanticBonds!;
        var spouses = inputs.Spouses!;

        var partners = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var partner in family.Keys)
            AddPartner(partners, partner, inputs.OwnerId);
        foreach (var partner in sworn)
            AddPartner(partners, partner, inputs.OwnerId);
        foreach (var partner in romantic)
            AddPartner(partners, partner, inputs.OwnerId);
        foreach (var partner in spouses)
            AddPartner(partners, partner, inputs.OwnerId);

        var resolved = new SortedDictionary<string, SpecialRelationType>(StringComparer.Ordinal);
        var conflicts = new List<string>();
        foreach (var partner in partners)
        {
            var candidates = new HashSet<SpecialRelationType>();
            var sources = new List<string>();
            if (family.TryGetValue(partner, out var roles) && roles.Count != 0)
            {
                foreach (var role in roles)
                    candidates.Add(ToSpecial(role));
                sources.Add($"family=[{string.Join(", ", roles)}]");
            }
            if (sworn.Contains(partner))
            {
                candidates.Add(SpecialRelationType.SWORN_BOND);
                sources.Add("sworn");
            }
            var isSpouse = spouses.Contains(partner);
            if (romantic.Contains(partner))
            {
                var romanticRole = isSpouse
                    ? SpecialRelationType.SPOUSE
                    : inputs.BelovedPartners?.Contains(partner) == true
                        ? SpecialRelationType.BELOVED
                        : SpecialRelationType.LOVER;
                candidates.Add(romanticRole);
                sources.Add("romantic");
            }
            if (isSpouse)
            {
                candidates.Add(SpecialRelationType.SPOUSE);
                sources.Add("spouseList");
            }

            if (candidates.Count == 0)
                continue;
            if (TryResolve(candidates, out var resolvedRole))
                resolved[partner] = resolvedRole;
            else
                conflicts.Add(
                    $"owner {inputs.OwnerId} partner {partner}: unresolved candidates " +
                    $"[{string.Join(", ", candidates.OrderBy(c => c.ToString(), StringComparer.Ordinal))}] " +
                    $"from {string.Join(", ", sources)}");
        }

        diagnostics = conflicts;
        if (conflicts.Count != 0)
            return false;
        result = resolved;
        return true;
    }

    private static bool TryResolve(HashSet<SpecialRelationType> candidates, out SpecialRelationType role)
    {
        role = default;
        var bloodRoles = candidates.Where(IsBloodRole).ToList();
        if (bloodRoles.Count > 1)
            return false;
        if (bloodRoles.Count == 1)
        {
            role = bloodRoles[0];
            return true;
        }
        if (candidates.Contains(SpecialRelationType.SPOUSE))
        {
            if (candidates.IsSubsetOf(new[]
                {
                    SpecialRelationType.SPOUSE,
                    SpecialRelationType.BELOVED,
                    SpecialRelationType.LOVER,
                    SpecialRelationType.SWORN_BOND,
                }))
            {
                role = SpecialRelationType.SPOUSE;
                return true;
            }
            return false;
        }
        if (candidates.Contains(SpecialRelationType.BELOVED))
        {
            if (candidates.IsSubsetOf(new[] { SpecialRelationType.BELOVED, SpecialRelationType.SWORN_BOND }))
            {
                role = SpecialRelationType.BELOVED;
                return true;
            }
            return false;
        }
        if (candidates.Contains(SpecialRelationType.LOVER))
        {
            if (candidates.IsSubsetOf(new[] { SpecialRelationType.LOVER, SpecialRelationType.SWORN_BOND }))
            {
                role = SpecialRelationType.LOVER;
                return true;
            }
            return false;
        }
        if (candidates.Count == 1)
        {
            role = candidates.Single();
            return true;
        }
        return false;
    }

    private static bool IsBloodRole(SpecialRelationType role) => role is
        SpecialRelationType.FATHER or
        SpecialRelationType.MOTHER or
        SpecialRelationType.CHILD or
        SpecialRelationType.BROTHER or
        SpecialRelationType.SISTER;

    private static void AddPartner(SortedSet<string> partners, string? partner, string ownerId)
    {
        if (!string.IsNullOrWhiteSpace(partner) && partner != ownerId)
            partners.Add(partner);
    }

    private static SpecialRelationType ToSpecial(FamilyRole role) => role switch
    {
        FamilyRole.FATHER => SpecialRelationType.FATHER,
        FamilyRole.MOTHER => SpecialRelationType.MOTHER,
        FamilyRole.CHILD => SpecialRelationType.CHILD,
        FamilyRole.BROTHER => SpecialRelationType.BROTHER,
        FamilyRole.SISTER => SpecialRelationType.SISTER,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
    };
}
