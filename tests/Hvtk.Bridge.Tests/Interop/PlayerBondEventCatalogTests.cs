using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class PlayerBondEventCatalogTests
{
    [Theory]
    [InlineData(HeroRelationType.SWORN_SIBLING)]
    [InlineData(HeroRelationType.SWORN_BOND)]
    public void SwornRelationSelectsVanillaSwornBrotherhoodSequence(HeroRelationType relationType)
    {
        var events = PlayerBondEventCatalog.SelectEventIds(relationType, npcHasSpouse: false);
        Assert.Equal(new[] { "1612805", "1916305", "1920205" }, events);
    }

    [Fact]
    public void LoverRelationSelectsUnmarriedOrMarriedConfessionEvent()
    {
        Assert.Equal(new[] { "1172008" },
            PlayerBondEventCatalog.SelectEventIds(HeroRelationType.LOVER, npcHasSpouse: false));
        Assert.Equal(new[] { "1197308" },
            PlayerBondEventCatalog.SelectEventIds(HeroRelationType.LOVER, npcHasSpouse: true));
    }

    [Fact]
    public void SpouseRelationSelectsHoldWeddingMissionSequence()
    {
        Assert.Equal(new[] { "1888805", "1897805", "1901005" },
            PlayerBondEventCatalog.SelectEventIds(HeroRelationType.SPOUSE, npcHasSpouse: false));

    }

    [Theory]
    [InlineData(HeroRelationType.STRANGER)]
    [InlineData(HeroRelationType.FRIEND)]
    [InlineData(HeroRelationType.RIVAL)]
    public void NonMilestoneRelationsReturnEmptyEventSequence(HeroRelationType relationType)
    {
        Assert.Empty(PlayerBondEventCatalog.SelectEventIds(relationType, npcHasSpouse: false));
    }
}
