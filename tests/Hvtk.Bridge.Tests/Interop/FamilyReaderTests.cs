using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class FamilyReaderTests
{
    [Fact]
    public void LiveFatherFailureKeepsIndependentMotherChildrenAndSiblings()
    {
        var read = FamilyReader.Read("child-A", () => throw new InvalidOperationException(),
            () => "mother", () => Array.Empty<string>(), () => new[] { "s", "s" })!;
        Assert.Null(read.Fathers);
        Assert.Equal("mother", Assert.Single(read.Mothers!));
        Assert.Empty(read.Children!);
        Assert.Equal(SiblingRole.SIBLING, Assert.Single(read.Siblings!).Value);
        Assert.Null(read.UnknownRoleCodes);
    }

    [Fact]
    public void InterruptedEnumerationAndInvalidReferencesNeverReportEmpty()
    {
        static IEnumerable<string> Broken()
        {
            yield return "a";
            throw new InvalidOperationException();
        }
        var read = FamilyReader.Read("owner", () => "owner", () => "", Broken, () => new[] { " " })!;
        Assert.Null(read.Fathers);
        Assert.Empty(read.Mothers!);
        Assert.Null(read.Children);
        Assert.Null(read.Siblings);
        Assert.Null(FamilyReader.Read("owner", () => null, () => null, () => null, () => null));
    }

    [Fact]
    public void ReadsEachDirectionWithoutResolvingCompetingRoles()
    {
        var child = FamilyReader.Read("child-A", () => "parent-B", () => null,
            () => null, () => new[] { "parent-B" })!;
        Assert.Equal("parent-B", Assert.Single(child.Fathers!));
        Assert.Equal(SiblingRole.SIBLING, child.Siblings!["parent-B"]);
        var parent = FamilyReader.Read("parent-B", () => null, () => null,
            () => new[] { "child-A", "child-A" }, () => null)!;
        Assert.Equal("child-A", Assert.Single(parent.Children!));
        Assert.Null(parent.Siblings);
    }

    [Fact]
    public void ScenarioSlotsSurviveMalformedMotherAndUnresolvedSibling()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var json = root.CreateSubdirectory("ThreeKingdom_Data/StreamingAssets/Json");
            File.WriteAllText(Path.Combine(json.FullName, "Ci_City.json"), "[]");
            File.WriteAllText(Path.Combine(json.FullName, "Hero.json"), """
                [
                  {"id":"child-A","father":"parent-B","mother":42,"children":"","family":"bro;sis;u","brother":"oath"},
                  {"id":"parent-B","father":"","mother":"","children":"child-A","family":""},
                  {"id":"bro","gender":0,"father":"","mother":"","children":"","family":""},
                  {"id":"sis","gender":1,"father":"","mother":"","children":"","family":""}
                ]
                """);
            var heroes = GameMetadataReader.Read(root.FullName, _ => { }).Heroes;
            var child = heroes["child-A"];
            Assert.Null(child.FamilyRoles);
            Assert.Equal("parent-B", Assert.Single(child.ScenarioFamily.Fathers!));
            Assert.Null(child.ScenarioFamily.Mothers);
            Assert.Empty(child.ScenarioFamily.Children!);
            var siblings = child.ScenarioFamily.Siblings!;
            Assert.Equal(SiblingRole.BROTHER, siblings["bro"]);
            Assert.Equal(SiblingRole.SISTER, siblings["sis"]);
            Assert.Equal(SiblingRole.SIBLING, siblings["u"]);
            Assert.DoesNotContain("oath", siblings.Keys);
            Assert.Equal("child-A", Assert.Single(heroes["parent-B"].ScenarioFamily.Children!));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
