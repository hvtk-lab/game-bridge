using Hvtk.Bridge.Game.Interop.Bonds;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class DisplaySamplesTests
{
    [Fact]
    public void CountsEveryRowButProbesOnlyTwoPerLabelAndCapture()
    {
        var samples = new DisplaySamples();
        for (var i = 0; i < 455; i++)
            Assert.Equal(i < 2, samples.Record("Unacquainted", false));
        Assert.True(samples.Record("Friend", true));
        Assert.Equal("mapped['Friend']=1 omitted['Unacquainted']=455 overflow=0", samples.Summary());
        samples.Clear();
        Assert.True(samples.Record("Unacquainted", false));
        Assert.Equal("omitted['Unacquainted']=1 overflow=0", samples.Summary());
    }

    [Fact]
    public void BoundsDistinctLabelsAndKeepsCountingExistingOnes()
    {
        var samples = new DisplaySamples();
        for (var i = 0; i < 32; i++)
            Assert.True(samples.Record(i.ToString(), false));
        Assert.False(samples.Record("unexpected", false));
        Assert.True(samples.Record("0", false));
        Assert.EndsWith("overflow=1", samples.Summary());
    }
}
