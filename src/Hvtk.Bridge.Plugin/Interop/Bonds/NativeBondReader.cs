using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>
/// Builds an independent three-slot <see cref="NativeBondSnapshot"/> from single-pass native reads (#81, D11/D17).
///
/// Guarantees:
/// - Each slot (<c>sworn</c>, <c>romance</c>, <c>spouse</c>) is resolved independently.
/// - Self-references and blank IDs are stripped.
/// - <c>romance</c> carries only <see cref="BondType.BELOVED"/> or <see cref="BondType.LOVER"/>;
///   partners confirmed in <c>spouse</c> belong strictly to <c>spouse</c>.
/// - When <c>romanticIds</c> has entries but <c>spouseIds</c> is unavailable, or when auxiliary
///   stage classification fails for an unmarried romantic partner, <c>romance</c> is marked
///   unavailable (<c>null</c>) without guessing — while <c>sworn</c> and <c>spouse</c> survive.
/// - Returns <c>null</c> only when all three slots are unavailable (never serializes empty maps for failures).
/// </summary>
internal static class NativeBondReader
{
    public static NativeBondSnapshot? Build(
        string ownerId,
        IReadOnlySet<string>? swornIds,
        IReadOnlySet<string>? romanticIds,
        IReadOnlySet<string>? spouseIds,
        Func<string, BondType?> classifyUnmarriedRomance)
    {
        var sworn = swornIds == null
            ? null
            : swornIds
                .Where(id => !string.IsNullOrWhiteSpace(id) && id != ownerId)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

        var spouse = spouseIds == null
            ? null
            : spouseIds
                .Where(id => !string.IsNullOrWhiteSpace(id) && id != ownerId)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

        IReadOnlyDictionary<string, BondType>? romance = null;
        if (romanticIds != null)
        {
            var filteredRomantic = romanticIds
                .Where(id => !string.IsNullOrWhiteSpace(id) && id != ownerId)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

            if (filteredRomantic.Length == 0)
            {
                romance = new SortedDictionary<string, BondType>(StringComparer.Ordinal);
            }
            else if (spouse == null)
            {
                // Native romantic dict contains both married spouses and unmarried partners;
                // without the spouse list, unmarried romance cannot be classified safely.
                romance = null;
            }
            else
            {
                var spouseSet = new HashSet<string>(spouse, StringComparer.Ordinal);
                var map = new SortedDictionary<string, BondType>(StringComparer.Ordinal);
                var complete = true;
                foreach (var partnerId in filteredRomantic)
                {
                    if (spouseSet.Contains(partnerId))
                        continue;
                    var classified = classifyUnmarriedRomance(partnerId);
                    if (classified is not (BondType.BELOVED or BondType.LOVER))
                    {
                        complete = false;
                        break;
                    }
                    map[partnerId] = classified.Value;
                }
                romance = complete ? map : null;
            }
        }

        if (sworn == null && romance == null && spouse == null)
            return null;

        return new NativeBondSnapshot(
            Sworn: sworn,
            Romance: romance,
            Spouse: spouse);
    }
}
