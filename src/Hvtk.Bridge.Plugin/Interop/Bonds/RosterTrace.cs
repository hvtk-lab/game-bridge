using System.Text.Json;

namespace Hvtk.Bridge.Game.Interop.Bonds;

// Local diagnostics only. Each line is a complete capture boundary.
// Values replace one source for one owner. Removal means no longer observed.
internal sealed class RosterTrace
{
    private Dictionary<string, string> previous = new();
    private Dictionary<string, string> current = new();
    private readonly string path;
    private int sequence;
    private int day;

    public RosterTrace(string path) => this.path = path;

    public void Begin(int gameDay)
    {
        current.Clear();
        day = gameDay;
    }

    public void Record(string key, string value) => current[key] = value;

    public void End()
    {
        var changes = current.Where(p => !previous.TryGetValue(p.Key, out var old) || old != p.Value)
            .ToDictionary(p => p.Key, p => p.Value);
        var removed = previous.Keys.Where(k => !current.ContainsKey(k)).ToArray();
        if (sequence != 0 && changes.Count == 0 && removed.Length == 0)
            return;
        var line = JsonSerializer.Serialize(new
        {
            sequence = sequence + 1, baseline = sequence == 0, gameDay = day,
            utc = DateTime.UtcNow, changes, removed
        });
        File.AppendAllText(path, line + Environment.NewLine);
        sequence++;
        (previous, current) = (current, previous);
    }
}
