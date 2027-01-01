using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>
/// Builds an independent three-slot <see cref="NativeBondSnapshot"/> from single-pass native reads (#81, D11/D17/D22).
///
/// Guarantees:
/// - Each slot (<c>sworn</c>, <c>romance</c>, <c>spouse</c>) is resolved independently.
/// - Self-references and blank IDs are stripped.
/// - <c>romance</c> carries only <see cref="BondType.BELOVED"/> or <see cref="BondType.LOVER"/>;
///   partners confirmed in <c>spouse</c> belong strictly to <c>spouse</c>.
/// - Partners confirmed in <c>romanticIds</c> (with readable <c>spouseIds</c>) whose unmarried subtype
///   cannot be proven are placed in <c>unclassifiedRomance</c> — never guessed as <see cref="BondType.LOVER"/>,
///   never turned into empty, and never discarding already-classified partners in <c>romance</c> (D22).
/// - When <c>romanticIds</c> has entries but <c>spouseIds</c> is unavailable, <c>romance</c> is marked
///   unavailable (<c>null</c>) — while <c>sworn</c> and <c>spouse</c> survive.
/// - Returns <c>null</c> only when all three slots are unavailable (never serializes empty maps for failures).
/// </summary>
internal static class NativeBondReader
{
    /// <summary>
    /// Pure D22 stage classifier for unmarried romantic partners.
    /// NPC-to-NPC pairs never infer <see cref="BondType.LOVER"/> from dictionary presence alone.
    /// </summary>
    public static BondType? ClassifyUnmarriedStage(
        bool isNpcToNpc,
        NativeRelationStage? observedStage)
    {
        if (isNpcToNpc || observedStage == null)
            return null;
        return observedStage.Stage switch
        {
            RelationStage.GIRLFRIEND => BondType.BELOVED,
            RelationStage.LOVER => BondType.LOVER,
            _ => null,
        };
    }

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
        IReadOnlyList<string>? unclassifiedRomance = null;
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
                var unclassified = new List<string>();
                foreach (var partnerId in filteredRomantic)
                {
                    if (spouseSet.Contains(partnerId))
                        continue;
                    var classified = classifyUnmarriedRomance(partnerId);
                    if (classified is BondType.BELOVED or BondType.LOVER)
                        map[partnerId] = classified.Value;
                    else
                        unclassified.Add(partnerId);
                }
                romance = map;
                unclassifiedRomance = unclassified.Count == 0 ? null : unclassified.ToArray();
            }
        }

        if (sworn == null && romance == null && spouse == null)
            return null;

        return new NativeBondSnapshot(
            Sworn: sworn,
            Romance: romance,
            Spouse: spouse,
            UnclassifiedRomance: unclassifiedRomance);
    }
}
