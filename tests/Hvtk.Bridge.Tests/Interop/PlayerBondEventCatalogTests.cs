using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests.Interop;

public sealed class PlayerBondEventCatalogTests
{
    [Fact]
    public void SwornCeremonyIdsMatchVanillaCeremony()
    {
        Assert.Equal("1915805", PlayerBondEventCatalog.SwornCeremonyEventId);
        Assert.Equal("1000705", PlayerBondEventCatalog.SwornCeremonyMissionId);
        Assert.Equal("10149405", PlayerBondEventCatalog.SwornCeremonyConversationId);
    }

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

    [Fact]
    public void RomanceMissionsMatchVanillaWeddingMissions()
    {
        Assert.Equal("1000105", PlayerBondEventCatalog.WeddingPrepMissionId);
        Assert.Equal("1000405", PlayerBondEventCatalog.WeddingHoldMissionId);
        Assert.Equal("10147705", PlayerBondEventCatalog.WeddingConversationId);
        Assert.Equal(new[] { "1000105", "1000405" }, PlayerBondEventCatalog.RomanceMissionIds);
    }

    [Theory]
    [InlineData(HeroRelationType.SWORN_SIBLING, "Brother")]
    [InlineData(HeroRelationType.SWORN_BOND, "Brother")]
    [InlineData(HeroRelationType.SPOUSE, "Couple")]
    [InlineData(HeroRelationType.LOVER, "Lover")]
    public void StageNameForMilestoneRelations(HeroRelationType relationType, string stage)
    {
        Assert.Equal(stage, PlayerBondEventCatalog.StageNameFor(relationType));
    }

    [Theory]
    [InlineData(HeroRelationType.STRANGER)]
    [InlineData(HeroRelationType.FRIEND)]
    public void StageNameForNonMilestoneRelationsIsNull(HeroRelationType relationType)
    {
        Assert.Null(PlayerBondEventCatalog.StageNameFor(relationType));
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
