namespace Hvtk.Bridge.Game.Interop.Bonds;

internal sealed class DisplaySamples
{
    private readonly SortedDictionary<string, int> counts = new(StringComparer.Ordinal);
    private int overflow;

    public void Clear()
    {
        counts.Clear();
        overflow = 0;
    }

    public bool Record(string label, bool mapped)
    {
        var key = $"{(mapped ? "mapped" : "omitted")}['{label}']";
        if (!counts.TryGetValue(key, out var count) && counts.Count >= 32)
        {
            overflow++;
            return false;
        }
        counts[key] = count + 1;
        return count < 2;
    }

    public string Summary() =>
        string.Join(" ", counts.Select(pair => $"{pair.Key}={pair.Value}")) + $" overflow={overflow}";
}
