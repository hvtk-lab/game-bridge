using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Formatting;
using Xunit;

namespace Hvtk.Bridge.Tests.Capture;

public sealed class HeroGenderResolverTests
{
    private static string Text(string key, object[] args) => key switch
    {
        "BROTHER" => "Brother",
        "SISTER" => "Sister",
        "SIBLING" => "Sibling",
        "CHILD" => "Child",
        "FATHER" => "Father",
        "MOTHER" => "Mother",
        "lookup.role.parent" => "Parent",
        "lookup.role.son" => "Son",
        "lookup.role.daughter" => "Daughter",
        "lookup.role.uncle" => "Uncle",
        "lookup.role.aunt" => "Aunt",
        "lookup.role.parentSibling" => "Parent's sibling",
        "lookup.role.nephew" => "Nephew",
        "lookup.role.niece" => "Niece",
        "lookup.role.siblingChild" => "Sibling's child",
        "lookup.role.grandfather" => "Grandfather",
        "lookup.role.grandmother" => "Grandmother",
        "lookup.role.grandparent" => "Grandparent",
        "lookup.sibling.full" => $"Full {args[0]}",
        "lookup.sibling.half" => $"Half {args[0]}",
        _ => key,
    };

    [Fact]
    public void G01_CaoPiSiblingsRenderFullAndHalfBrotherSisterWithoutDuplicateHistoricalRows()
    {
        var identities = new NativeHeroIdentitySnapshot(new Dictionary<string, string>
        {
            ["WJ10112"] = "WJ9",     // Cao Zhi
            ["WJ10109"] = "WJ5",     // Cao Zhang
            ["WJ10644"] = "WJ3",     // Cao Xiong
            ["WJ10199"] = "WJ10",    // Cao Jie
            ["WJ1014515"] = "WJ7",   // Cao Chong
        });
        var metadata = new Dictionary<string, HeroGender>
        {
            ["WJ10112"] = HeroGender.MALE,
            ["WJ10109"] = HeroGender.MALE,
            ["WJ10644"] = HeroGender.MALE,
            ["WJ10199"] = HeroGender.FEMALE,
            ["WJ1014515"] = HeroGender.MALE,
        };
        var active = new HashSet<string> { "WJ10104", "WJ9", "WJ5", "WJ3", "WJ10", "WJ7" };
        var genders = HeroGenderResolver.ResolveUiGenders(
            runtimeGenders: new Dictionary<string, HeroGender>(),
            readMetadataGender: id => metadata.TryGetValue(id, out var g) ? g : null,
            identities: identities,
            activeHeroIds: active);

        Assert.Equal("Full Brother", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Brother, SiblingCertainty: LookupSiblingCertainty.FULL),
            genders["WJ9"], Text, includeQualifiers: false));
        Assert.Equal("Full Brother", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling, SiblingCertainty: LookupSiblingCertainty.FULL),
            genders["WJ5"], Text, includeQualifiers: false));
        Assert.Equal("Full Brother", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling, SiblingCertainty: LookupSiblingCertainty.FULL),
            genders["WJ3"], Text, includeQualifiers: false));
        Assert.Equal("Full Sister", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling, SiblingCertainty: LookupSiblingCertainty.FULL),
            genders["WJ10"], Text, includeQualifiers: false));
        Assert.Equal("Half Brother", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling, SiblingCertainty: LookupSiblingCertainty.HALF),
            genders["WJ7"], Text, includeQualifiers: false));
    }

    [Fact]
    public void G02_RuntimeUnknownChildUncleAuntNephewNieceUseVerifiedHistoricalMetadata()
    {
        var identities = new NativeHeroIdentitySnapshot(new Dictionary<string, string>
        {
            ["WJ10112"] = "WJ9",
            ["WJ10199"] = "WJ10",
        });
        var metadata = new Dictionary<string, HeroGender>
        {
            ["WJ10112"] = HeroGender.MALE,
            ["WJ10199"] = HeroGender.FEMALE,
        };
        var active = new HashSet<string> { "WJ10001", "WJ9", "WJ10" };
        var genders = HeroGenderResolver.ResolveUiGenders(
            runtimeGenders: new Dictionary<string, HeroGender> { ["WJ9"] = HeroGender.UNKNOWN, ["WJ10"] = HeroGender.UNKNOWN },
            readMetadataGender: id => metadata.TryGetValue(id, out var g) ? g : null,
            identities: identities,
            activeHeroIds: active);

        Assert.Equal("Son", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Child), genders["WJ9"], Text, false));
        Assert.Equal("Daughter", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Child), genders["WJ10"], Text, false));
        Assert.Equal("Uncle", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.ParentSibling), genders["WJ9"], Text, false));
        Assert.Equal("Aunt", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.ParentSibling), genders["WJ10"], Text, false));
        Assert.Equal("Nephew", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.SiblingChild), genders["WJ9"], Text, false));
        Assert.Equal("Niece", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.SiblingChild), genders["WJ10"], Text, false));
        // Reverse child-only parent fact remains neutral Parent.
        Assert.Equal("Parent", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Parent), genders["WJ9"], Text, false));
    }

    [Fact]
    public void G03_RuntimeGenderWinsOverConflictingMetadataAndQuarantinedAliasesStayNeutral()
    {
        var identities = new NativeHeroIdentitySnapshot(new Dictionary<string, string>
        {
            ["WJ10112"] = "WJ9",   // known runtime FEMALE wins over historical MALE
            ["WJ10109"] = "WJ5",   // both endpoints active -> quarantined!
            ["WJ10001"] = "WJ8",   // duplicate target WJ8 -> quarantined!
            ["WJ10002"] = "WJ8",
        });
        var metadata = new Dictionary<string, HeroGender>
        {
            ["WJ10112"] = HeroGender.MALE,
            ["WJ10109"] = HeroGender.MALE,
            ["WJ10001"] = HeroGender.MALE,
            ["WJ10002"] = HeroGender.FEMALE,
        };
        var active = new HashSet<string> { "WJ9", "WJ10109", "WJ5", "WJ8" };
        var genders = HeroGenderResolver.ResolveUiGenders(
            runtimeGenders: new Dictionary<string, HeroGender> { ["WJ9"] = HeroGender.FEMALE },
            readMetadataGender: id => metadata.TryGetValue(id, out var g) ? g : null,
            identities: identities,
            activeHeroIds: active);

        Assert.Equal(HeroGender.FEMALE, genders["WJ9"]);
        Assert.False(genders.ContainsKey("WJ5"));
        Assert.False(genders.ContainsKey("WJ8"));

        var g5 = genders.GetValueOrDefault("WJ5", HeroGender.UNKNOWN);
        Assert.Equal("Child", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Child), g5, Text, false));
        Assert.Equal("Sibling", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling), g5, Text, false));
    }

    [Fact]
    public void G04_ExplicitRoleWithoutMetadataDeceasedAncestorAndCampaignSwitchWj0Isolation()
    {
        // Explicit BROTHER without metadata stays Brother; SIBLING without certainty does not invent Full/Half.
        Assert.Equal("Brother", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Brother), HeroGender.UNKNOWN, Text, false));
        Assert.Equal("Sibling", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Sibling), HeroGender.UNKNOWN, Text, false));

        // Deceased ancestor WJ10819 (no active snapshot) resolves Grandfather from exact-ID metadata.
        var metadata = new Dictionary<string, HeroGender>
        {
            ["WJ10819"] = HeroGender.MALE,
            ["WJ1029215"] = HeroGender.MALE,
            ["WJ11049"] = HeroGender.FEMALE,
        };
        var campaignA = HeroGenderResolver.ResolveUiGenders(
            runtimeGenders: new Dictionary<string, HeroGender>(),
            readMetadataGender: id => metadata.TryGetValue(id, out var g) ? g : null,
            identities: new NativeHeroIdentitySnapshot(new Dictionary<string, string> { ["WJ1029215"] = "WJ0" }),
            activeHeroIds: new HashSet<string> { "WJ0" },
            additionalHeroIds: new[] { "WJ10819" });
        Assert.Equal(HeroGender.MALE, campaignA["WJ0"]);
        Assert.Equal("Grandfather", LookupDetailFormatter.FormatFactLabel(
            new LookupFact(LookupFactCategory.FAMILY, LookupFactCode.Grandparent), campaignA["WJ10819"], Text, false));

        // Campaign B maps WJ11049 (FEMALE) -> WJ0; must not leak Campaign A's MALE.
        var campaignB = HeroGenderResolver.ResolveUiGenders(
            runtimeGenders: new Dictionary<string, HeroGender>(),
            readMetadataGender: id => metadata.TryGetValue(id, out var g) ? g : null,
            identities: new NativeHeroIdentitySnapshot(new Dictionary<string, string> { ["WJ11049"] = "WJ0" }),
            activeHeroIds: new HashSet<string> { "WJ0" });
        Assert.Equal(HeroGender.FEMALE, campaignB["WJ0"]);
    }
}
