using System.Text.Json;
using Hvtk.Bridge.Game.Interop.Bonds;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class RosterTraceTests
{
    [Fact]
    public void WritesBaselineThenOnlyChangedAndMissingSources()
    {
        var path = Path.GetTempFileName();
        try
        {
            var trace = new RosterTrace(path);
            foreach (var day in new[] { 1, 2, 3 })
            {
                trace.Begin(day);
                trace.Record("a/state/levels", day == 3 ? "[]" : "[b:0]");
                trace.Record("b/state/levels", "unavailable");
                trace.Record("a/player/p", "label='Relative' mapped=unmapped");
                if (day != 3)
                    trace.Record("c/special", "[a:BROTHER]");
                trace.End();
            }
            var lines = File.ReadAllLines(path);
            Assert.Equal(2, lines.Length);
            var first = JsonSerializer.Deserialize<JsonElement>(lines[0]);
            Assert.True(first.GetProperty("baseline").GetBoolean());
            var baseline = first.GetProperty("changes");
            Assert.Equal("[b:0]", baseline.GetProperty("a/state/levels").GetString());
            Assert.Equal("unavailable", baseline.GetProperty("b/state/levels").GetString());
            Assert.Contains("Relative", baseline.GetProperty("a/player/p").GetString());
            var delta = JsonSerializer.Deserialize<JsonElement>(lines[1]);
            Assert.False(delta.GetProperty("baseline").GetBoolean());
            Assert.Equal(3, delta.GetProperty("gameDay").GetInt32());
            Assert.Single(delta.GetProperty("changes").EnumerateObject());
            Assert.Equal("[]", delta.GetProperty("changes").GetProperty("a/state/levels").GetString());
            Assert.Equal("c/special", delta.GetProperty("removed")[0].GetString());
        }
        finally { File.Delete(path); }
    }
}
