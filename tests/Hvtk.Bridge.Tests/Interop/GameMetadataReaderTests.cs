using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class GameMetadataReaderTests
{
    [Fact]
    public void EmitsContractRelationsAfterResolvingFamilyReferences()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var json = root.CreateSubdirectory("ThreeKingdom_Data/StreamingAssets/Json");
            File.WriteAllText(Path.Combine(json.FullName, "Ci_City.json"), "[]");
            File.WriteAllText(Path.Combine(json.FullName, "Hero.json"), """
                [
                  {"id":"a","family":"b;c;unknown;dad","father":"dad","mother":"mom","children":"kid","brother":"ally"},
                  {"id":"b","gender":0},
                  {"id":"c","gender":1}
                ]
                """);
            var relations = GameMetadataReader.Read(root.FullName, message => Assert.Fail(message)).Heroes["a"].Relations;
            Assert.Equal(HeroRelationType.BROTHER, relations["b"]);
            Assert.Equal(HeroRelationType.SISTER, relations["c"]);
            Assert.Equal(HeroRelationType.FATHER, relations["dad"]);
            Assert.Equal(HeroRelationType.MOTHER, relations["mom"]);
            Assert.Equal(HeroRelationType.CHILDREN, relations["kid"]);
            Assert.Equal(HeroRelationType.SWORN_BOND, relations["ally"]);
            Assert.DoesNotContain("unknown", relations.Keys);
            var familyRoles = GameMetadataReader.Read(root.FullName, message => Assert.Fail(message)).Heroes["a"].FamilyRoles;
            Assert.Equal(new[] { FamilyRole.BROTHER }, familyRoles["b"]);
            Assert.Equal(new[] { FamilyRole.SISTER }, familyRoles["c"]);
            Assert.Equal(new[] { FamilyRole.FATHER }, familyRoles["dad"]);
            Assert.Equal(new[] { FamilyRole.MOTHER }, familyRoles["mom"]);
            Assert.Equal(new[] { FamilyRole.CHILD }, familyRoles["kid"]);
            Assert.DoesNotContain("unknown", familyRoles.Keys);
            Assert.DoesNotContain("ally", familyRoles.Keys);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void LogsMalformedRelationshipFieldsAndEntries()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var json = root.CreateSubdirectory("ThreeKingdom_Data/StreamingAssets/Json");
            File.WriteAllText(Path.Combine(json.FullName, "Ci_City.json"), "[]");
            File.WriteAllText(Path.Combine(json.FullName, "Hero.json"), """
                [
                  {"id":"a","family":"/9;ok","father":42,"children":"kid"},
                  {"id":"ok","gender":0}
                ]
                """);
            var logs = new List<string>();
            var heroes = GameMetadataReader.Read(root.FullName, logs.Add).Heroes;
            Assert.Contains(logs, m => m.Contains("Malformed relationship entry") && m.Contains("'a'"));
            Assert.Contains(logs, m => m.Contains("Malformed relationship field 'father'"));
            var hero = heroes["a"];
            Assert.Equal(new[] { FamilyRole.BROTHER }, hero.FamilyRoles["ok"]);
            Assert.Equal(new[] { FamilyRole.CHILD }, hero.FamilyRoles["kid"]);
            Assert.DoesNotContain("", hero.FamilyRoles.Keys);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void PreservesMultipleFamilyRolesForOnePartner()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var json = root.CreateSubdirectory("ThreeKingdom_Data/StreamingAssets/Json");
            File.WriteAllText(Path.Combine(json.FullName, "Ci_City.json"), "[]");
            File.WriteAllText(Path.Combine(json.FullName, "Hero.json"), """
                [
                  {"id":"a","family":"dad;sis","father":"dad","children":"kid"},
                  {"id":"dad","gender":0},
                  {"id":"sis","gender":1}
                ]
                """);
            var familyRoles = GameMetadataReader.Read(root.FullName, message => Assert.Fail(message)).Heroes["a"].FamilyRoles;
            Assert.Equal(new[] { FamilyRole.FATHER, FamilyRole.BROTHER }, familyRoles["dad"]);
            Assert.Equal(new[] { FamilyRole.SISTER }, familyRoles["sis"]);
            Assert.Equal(new[] { FamilyRole.CHILD }, familyRoles["kid"]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
