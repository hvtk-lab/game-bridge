using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;
using static Hvtk.Bridge.Game.Interop.Bonds.SpecialRelationsNormalizer;

namespace Hvtk.Bridge.Tests;

public sealed class SpecialRelationsNormalizerTests
{
    private static Inputs Inputs(
        IReadOnlyDictionary<string, IReadOnlyList<FamilyRole>>? family = null,
        IReadOnlySet<string>? sworn = null,
        IReadOnlySet<string>? romantic = null,
        IReadOnlySet<string>? spouses = null,
        IReadOnlySet<string>? beloved = null,
        string owner = "owner") =>
        new(owner,
            family ?? new Dictionary<string, IReadOnlyList<FamilyRole>>(),
            sworn ?? new HashSet<string>(),
            romantic ?? new HashSet<string>(),
            spouses ?? new HashSet<string>(),
            beloved);

    private static Dictionary<string, IReadOnlyList<FamilyRole>> Family(params (string Partner, FamilyRole Role)[] entries) =>
        entries.GroupBy(e => e.Partner)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FamilyRole>)g.Select(e => e.Role).ToArray());

    private static HashSet<string> Set(params string[] ids) => new(ids, StringComparer.Ordinal);

    [Fact]
    public void SpouseInBothRomanceSourcesResolvesToSingleSpouse()
    {
        Assert.True(TryNormalize(
            Inputs(romantic: Set("wife"), spouses: Set("wife")),
            out var result, out var diagnostics));
        Assert.Empty(diagnostics);
        Assert.Equal(SpecialRelationType.SPOUSE, result!["wife"]);
        Assert.Single(result);
    }

    [Fact]
    public void RomanticEntryAbsentFromSpouseListIsLover()
    {
        Assert.True(TryNormalize(Inputs(romantic: Set("lover")), out var result, out _));
        Assert.Equal(SpecialRelationType.LOVER, result!["lover"]);
    }

    [Fact]
    public void RomanticEntryWithGirlfriendStageIsBelovedAndBeatsStaleSworn()
    {
        Assert.True(TryNormalize(
            Inputs(sworn: Set("beloved"), romantic: Set("beloved", "lover"), beloved: Set("beloved")),
            out var result, out var diagnostics));
        Assert.Empty(diagnostics);
        Assert.Equal(SpecialRelationType.BELOVED, result!["beloved"]);
        Assert.Equal(SpecialRelationType.LOVER, result["lover"]);
    }

    [Fact]
    public void SpouseStillWinsEvenIfBelovedPartnerSetContainsPartner()
    {
        Assert.True(TryNormalize(
            Inputs(romantic: Set("wife"), spouses: Set("wife"), beloved: Set("wife")),
            out var result, out var diagnostics));
        Assert.Empty(diagnostics);
        Assert.Equal(SpecialRelationType.SPOUSE, result!["wife"]);
    }

    [Fact]
    public void StaleSwornBesideConfirmedRomanceYieldsToRomanticRole()
    {
        Assert.True(TryNormalize(
            Inputs(sworn: Set("a", "b"), romantic: Set("a"), spouses: Set("b")),
            out var result, out _));
        Assert.Equal(SpecialRelationType.LOVER, result!["a"]);
        Assert.Equal(SpecialRelationType.SPOUSE, result!["b"]);
    }

    [Fact]
    public void FamilyAndSwornRolesStayIndependentPerPartner()
    {
        Assert.True(TryNormalize(
            Inputs(
                family: Family(("dad", FamilyRole.FATHER), ("kid", FamilyRole.CHILD), ("sis", FamilyRole.SISTER)),
                sworn: Set("brother")),
            out var result, out _));
        Assert.Equal(SpecialRelationType.FATHER, result!["dad"]);
        Assert.Equal(SpecialRelationType.CHILD, result["kid"]);
        Assert.Equal(SpecialRelationType.SISTER, result["sis"]);
        Assert.Equal(SpecialRelationType.SWORN_BOND, result["brother"]);
    }

    [Fact]
    public void ConflictingFamilyRolesFailWholeMapWithDiagnostic()
    {
        Assert.False(TryNormalize(
            Inputs(family: Family(("dad", FamilyRole.FATHER), ("dad", FamilyRole.BROTHER))),
            out var result, out var diagnostics));
        Assert.Null(result);
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("owner", diagnostic);
        Assert.Contains("dad", diagnostic);
        Assert.Contains("FATHER", diagnostic);
        Assert.Contains("BROTHER", diagnostic);
    }

    [Fact]
    public void SingleBloodRoleWinsOverSpouseBelovedLoverAndSworn()
    {
        Assert.True(TryNormalize(
            Inputs(
                family: Family(
                    ("wife", FamilyRole.SISTER),
                    ("beloved", FamilyRole.CHILD),
                    ("lover", FamilyRole.MOTHER),
                    ("sworn", FamilyRole.BROTHER)),
                sworn: Set("sworn", "wife"),
                romantic: Set("beloved", "lover", "wife"),
                spouses: Set("wife"),
                beloved: Set("beloved")),
            out var result, out var diagnostics));
        Assert.Empty(diagnostics);
        Assert.Equal(SpecialRelationType.SISTER, result!["wife"]);
        Assert.Equal(SpecialRelationType.CHILD, result["beloved"]);
        Assert.Equal(SpecialRelationType.MOTHER, result["lover"]);
        Assert.Equal(SpecialRelationType.BROTHER, result["sworn"]);
    }

    [Theory]
    [InlineData(RelationLevel.ACQUAINTED, 1)]
    [InlineData(RelationLevel.FRIEND, 2)]
    [InlineData(RelationLevel.GOOD_FRIEND, 3)]
    [InlineData(RelationLevel.BEST_FRIEND, 4)]
    public void MapsPositiveFriendshipRestorationLevels(RelationLevel level, int expected)
    {
        Assert.True(Hvtk.Bridge.Game.Interop.World.NativeRelationCodes.TryToFriendshipCode(level, out var code));
        Assert.Equal(expected, code);
    }

    [Theory]
    [InlineData(RelationLevel.UNACQUAINTED)]
    [InlineData(RelationLevel.GRUDGE)]
    [InlineData(RelationLevel.BONDED)]
    [InlineData(RelationLevel.KINDRED)]
    [InlineData(RelationLevel.LIFEBOUND)]
    public void RejectsNonFriendshipRestorationLevels(RelationLevel level)
    {
        Assert.False(Hvtk.Bridge.Game.Interop.World.NativeRelationCodes.TryToFriendshipCode(level, out _));
    }

    [Theory]
    [InlineData("family")]
    [InlineData("sworn")]
    [InlineData("romantic")]
    [InlineData("spouses")]
    public void UnavailableInputFailsWholeMap(string missing)
    {
        var inputs = missing switch
        {
            "family" => new Inputs("owner", null, Set(), Set(), Set()),
            "sworn" => new Inputs("owner", Family(), null, Set(), Set()),
            "romantic" => new Inputs("owner", Family(), Set(), null, Set()),
            _ => new Inputs("owner", Family(), Set(), Set(), null),
        };
        Assert.False(TryNormalize(inputs, out var result, out var diagnostics));
        Assert.Null(result);
        Assert.Contains(diagnostics, d => d.Contains("unavailable"));
    }

    [Fact]
    public void EmptySourcesNormalizeToEmptyMapAndSelfLinksAreDropped()
    {
        Assert.True(TryNormalize(
            Inputs(
                family: Family(("owner", FamilyRole.BROTHER)),
                sworn: Set("owner"),
                romantic: Set("owner"),
                spouses: Set("owner")),
            out var result, out _));
        Assert.Empty(result!);
    }

    [Fact]
    public void NormalizationIsDeterministicRegardlessOfInputOrder()
    {
        var first = Inputs(
            family: Family(("dad", FamilyRole.FATHER), ("sis", FamilyRole.SISTER), ("kid", FamilyRole.CHILD)),
            sworn: Set("buddy", "wife"),
            romantic: Set("wife", "lover"),
            spouses: Set("wife"));
        var second = Inputs(
            family: Family(("kid", FamilyRole.CHILD), ("sis", FamilyRole.SISTER), ("dad", FamilyRole.FATHER)),
            sworn: Set("wife", "buddy"),
            romantic: Set("lover", "wife"),
            spouses: Set("wife"));
        Assert.True(TryNormalize(first, out var a, out _));
        Assert.True(TryNormalize(second, out var b, out _));
        Assert.Equal(a, b);
        Assert.Equal(new[] { "buddy", "dad", "kid", "lover", "sis", "wife" }, a!.Keys);
    }

    [Fact]
    public void IdenticalFamilyRolesDeduplicate()
    {
        Assert.True(TryNormalize(
            Inputs(family: new Dictionary<string, IReadOnlyList<FamilyRole>>
            {
                ["sis"] = new[] { FamilyRole.SISTER, FamilyRole.SISTER },
            }),
            out var result, out _));
        Assert.Equal(SpecialRelationType.SISTER, result!["sis"]);
    }
}
