using Hvtk.Bridge.Game.Interop.Bonds;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class ProfileTraceTests
{
    [Theory]
    [InlineData(0, true, true, false, false, "up:total>350")]
    [InlineData(0, false, false, false, true, "up:total>500")]
    [InlineData(0, true, true, true, true, "up:total>300")]
    [InlineData(1, true, true, false, false, "up:favor>200,total>750 down:total<150")]
    [InlineData(2, false, false, false, true, "up:favor>200,total>700 down:total<150")]
    [InlineData(3, true, true, true, false, "up:favor>400,total>1050 down:total<400")]
    [InlineData(4, false, false, false, false, "up:favor>400,total>1000 down:total<500")]
    [InlineData(7, true, true, false, false, "not-surveyed")]
    public void SeparatesTraitModifiersAndStageGates(int stage, bool sameGender, bool sincere,
        bool likesFriends, bool cautious, string expected) =>
        Assert.Equal(expected, ProfileTrace.FriendshipCondition(stage, sameGender, sincere, likesFriends, cautious));

    [Theory]
    [InlineData(1, false, 600)]
    [InlineData(2, false, 600)]
    [InlineData(3, false, 700)]
    [InlineData(4, true, 900)]
    public void ReproducesProfileDisplayBranch(int level, bool bonus, int expected) =>
        Assert.Equal(expected, ProfileTrace.FriendshipCap(1, level, bonus));

    [Theory]
    [InlineData(7, 5)]
    [InlineData(8, 6)]
    [InlineData(9, 7)]
    [InlineData(10, 4)]
    [InlineData(0, -1)]
    [InlineData(1, 99)]
    public void DoesNotPredictFriendshipLimitsOutsideSurvey(int stage, int level) =>
        Assert.Null(ProfileTrace.FriendshipCap(stage, level, true));
}
