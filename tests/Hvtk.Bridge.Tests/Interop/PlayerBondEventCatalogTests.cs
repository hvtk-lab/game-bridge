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
        var events = PlayerBondEventCatalog.SelectEventIds(BondType.SWORN_BOND, npcHasSpouse: false);
        Assert.Equal(new[] { "1612805", "1916305", "1920205" }, events);
    }

    [Fact]
    public void BelovedAndLoverSelectAppropriateConfessionEvents()
    {
        Assert.Equal(new[] { "1172008" },
            PlayerBondEventCatalog.SelectEventIds(BondType.BELOVED, npcHasSpouse: false));
        Assert.Equal(new[] { "1172008" },
            PlayerBondEventCatalog.SelectEventIds(BondType.LOVER, npcHasSpouse: false));
        Assert.Equal(new[] { "1197308" },
            PlayerBondEventCatalog.SelectEventIds(BondType.LOVER, npcHasSpouse: true));
    }

    [Fact]
    public void SpouseRelationSelectsHoldWeddingMissionSequence()
    {
        Assert.Equal(new[] { "1888805", "1897805", "1901005" },
            PlayerBondEventCatalog.SelectEventIds(BondType.SPOUSE, npcHasSpouse: false));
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
    [InlineData(BondType.SWORN_BOND, "Brother")]
    [InlineData(BondType.BELOVED, "GirlFriend")]
    [InlineData(BondType.SPOUSE, "Couple")]
    [InlineData(BondType.LOVER, "Lover")]
    public void StageNameForMilestoneRelations(BondType relation, string stage)
    {
        Assert.Equal(stage, PlayerBondEventCatalog.StageNameFor(relation));
    }

    [Fact]
    public void BondTypeExcludesBloodKinshipRoles()
    {
        Assert.Equal(
            new[] { BondType.SWORN_BOND, BondType.BELOVED, BondType.LOVER, BondType.SPOUSE },
            Enum.GetValues<BondType>());
    }
}
