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

    [Fact]
    public void SwornRelationSelectsVanillaSwornBrotherhoodSequence()
    {
        var events = PlayerBondEventCatalog.SelectEventIds(SpecialRelationType.SWORN_BOND, npcHasSpouse: false);
        Assert.Equal(new[] { "1612805", "1916305", "1920205" }, events);
    }

    [Fact]
    public void BelovedAndLoverSelectAppropriateConfessionEvents()
    {
        Assert.Equal(new[] { "1172008" },
            PlayerBondEventCatalog.SelectEventIds(SpecialRelationType.BELOVED, npcHasSpouse: false));
        Assert.Equal(new[] { "1172008" },
            PlayerBondEventCatalog.SelectEventIds(SpecialRelationType.LOVER, npcHasSpouse: false));
        Assert.Equal(new[] { "1197308" },
            PlayerBondEventCatalog.SelectEventIds(SpecialRelationType.LOVER, npcHasSpouse: true));
    }

    [Fact]
    public void SpouseRelationSelectsHoldWeddingMissionSequence()
    {
        Assert.Equal(new[] { "1888805", "1897805", "1901005" },
            PlayerBondEventCatalog.SelectEventIds(SpecialRelationType.SPOUSE, npcHasSpouse: false));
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
    [InlineData(SpecialRelationType.SWORN_BOND, "Brother")]
    [InlineData(SpecialRelationType.BELOVED, "GirlFriend")]
    [InlineData(SpecialRelationType.SPOUSE, "Couple")]
    [InlineData(SpecialRelationType.LOVER, "Lover")]
    public void StageNameForMilestoneRelations(SpecialRelationType relation, string stage)
    {
        Assert.Equal(stage, PlayerBondEventCatalog.StageNameFor(relation));
    }

    [Theory]
    [InlineData(SpecialRelationType.FATHER)]
    [InlineData(SpecialRelationType.MOTHER)]
    [InlineData(SpecialRelationType.CHILD)]
    [InlineData(SpecialRelationType.BROTHER)]
    [InlineData(SpecialRelationType.SISTER)]
    public void StageNameAndEventsForKinshipRolesAreEmpty(SpecialRelationType relation)
    {
        Assert.Null(PlayerBondEventCatalog.StageNameFor(relation));
        Assert.Empty(PlayerBondEventCatalog.SelectEventIds(relation, npcHasSpouse: false));
    }
}
