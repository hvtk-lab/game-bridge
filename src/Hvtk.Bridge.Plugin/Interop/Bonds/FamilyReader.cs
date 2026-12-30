using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Bonds;

/// <summary>Read each slot atomically. Native enumeration can fail after returning some entries.</summary>
internal static class FamilyReader
{
    public static NativeFamilySnapshot? Read(string owner, Func<string?> father, Func<string?> mother,
        Func<IEnumerable<string>?> children, Func<IEnumerable<string>?> siblings)
    {
        var fathers = Parent(owner, father);
        var mothers = Parent(owner, mother);
        var childIds = Members(owner, children);
        var siblingIds = Members(owner, siblings);
        if (fathers == null && mothers == null && childIds == null && siblingIds == null)
            return null;

        // Runtime membership alone supplies no sex-specific label or role code.
        return new NativeFamilySnapshot(fathers, mothers, childIds,
            siblingIds?.ToDictionary(id => id, _ => SiblingRole.SIBLING, StringComparer.Ordinal));
    }

    private static string[]? Parent(string owner, Func<string?> read)
    {
        try
        {
            var id = read();
            if (id == null || id == owner) return null;
            if (id.Length == 0) return Array.Empty<string>();
            return id.Trim() == id ? new[] { id } : null;
        }
        catch (Exception) { return null; }
    }

    private static string[]? Members(string owner, Func<IEnumerable<string>?> read)
    {
        try
        {
            var values = read();
            if (values == null) return null;
            var result = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in values)
            {
                if (string.IsNullOrWhiteSpace(id) || id.Trim() != id || id == owner) return null;
                result.Add(id);
            }
            return result.ToArray();
        }
        catch (Exception) { return null; }
    }
}
