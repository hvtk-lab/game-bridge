using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;
using Xunit;

namespace Hvtk.Bridge.Tests;

public sealed class GameMetadataReaderTests
{
    [Fact]
    public void KeepsFamilyRolesSeparateFromSwornAndSpouseSets()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var json = root.CreateSubdirectory("ThreeKingdom_Data/StreamingAssets/Json");
            File.WriteAllText(Path.Combine(json.FullName, "Ci_City.json"), "[]");
            File.WriteAllText(Path.Combine(json.FullName, "Hero.json"), """
                [
                  {"id":"a","family":"b;c","father":"dad","mother":"mom","children":"kid","brother":"ally","couple":"wife"},
                  {"id":"b","gender":0,"family":"","father":"","mother":"","children":""},
                  {"id":"c","gender":1,"family":"","father":"","mother":"","children":""}
                ]
                """);
            var hero = GameMetadataReader.Read(root.FullName, message => Assert.Fail(message)).Heroes["a"];
            Assert.Contains("ally", hero.SwornBonds);
            Assert.DoesNotContain("b", hero.SwornBonds);
            Assert.Contains("wife", hero.Spouses);
            Assert.DoesNotContain("wife", hero.FamilyRoles!.Keys);
            Assert.DoesNotContain("ally", hero.FamilyRoles.Keys);
            Assert.Equal(new[] { FamilyRole.BROTHER }, hero.FamilyRoles["b"]);
            Assert.Equal(new[] { FamilyRole.SISTER }, hero.FamilyRoles["c"]);
            Assert.Equal(new[] { FamilyRole.FATHER }, hero.FamilyRoles["dad"]);
            Assert.Equal(new[] { FamilyRole.MOTHER }, hero.FamilyRoles["mom"]);
            Assert.Equal(new[] { FamilyRole.CHILD }, hero.FamilyRoles["kid"]);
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
                  {"id":"a","family":"/9;ok","father":42,"mother":"","children":"kid"},
                  {"id":"missing","family":"","father":"dad","mother":""},
                  {"id":"unknown","family":"absent","father":"","mother":"","children":""},
                  {"id":"bad","family":"","father":42,"mother":"","children":""},
                  {"id":"ok","gender":0,"family":"","father":"","mother":"","children":""}
                ]
                """);
            var logs = new List<string>();
            var heroes = GameMetadataReader.Read(root.FullName, logs.Add).Heroes;
            Assert.Contains(logs, m => m.Contains("Malformed relationship entry") && m.Contains("'a'"));
            Assert.Contains(logs, m => m.Contains("Malformed relationship field 'father'"));
            var hero = heroes["a"];
            Assert.Null(hero.FamilyRoles);
            Assert.Null(heroes["missing"].FamilyRoles);
            Assert.Null(heroes["unknown"].FamilyRoles);
            Assert.Null(heroes["bad"].FamilyRoles);
            Assert.Equal(new[] { "kid" }, hero.ScenarioFamily.Children);
            Assert.Empty(heroes["ok"].FamilyRoles!);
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
                  {"id":"a","family":"dad;sis","father":"dad","mother":"","children":"kid"},
                  {"id":"dad","gender":0,"family":"","father":"","mother":"","children":""},
                  {"id":"sis","gender":1,"family":"","father":"","mother":"","children":""}
                ]
                """);
            var familyRoles = GameMetadataReader.Read(root.FullName, message => Assert.Fail(message)).Heroes["a"].FamilyRoles!;
            Assert.Equal(new[] { FamilyRole.FATHER, FamilyRole.BROTHER }, familyRoles["dad"]);
            Assert.Equal(new[] { FamilyRole.SISTER }, familyRoles["sis"]);
            Assert.Equal(new[] { FamilyRole.CHILD }, familyRoles["kid"]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void ParsesGentryInfoContainingRawControlCharactersInsideStrings()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var json = root.CreateSubdirectory("ThreeKingdom_Data/StreamingAssets/Json");
            File.WriteAllText(Path.Combine(json.FullName, "Hero.json"), "[]");
            File.WriteAllText(Path.Combine(json.FullName, "Ci_City.json"), "[]");
            File.WriteAllText(
                Path.Combine(json.FullName, "GentryInfo.json"),
                "[{\"id\":\"GI100715\",\"name\":\"Cao\tClan\r\",\"member\":\"WJ10001;WJ10036\"}]");

            var metadata = GameMetadataReader.Read(root.FullName, message => Assert.Fail(message));
            Assert.True(metadata.ScenarioClansComplete);
            Assert.Equal(new[] { "WJ10001", "WJ10036" }, metadata.ScenarioClans["GI100715"].MemberHeroIds);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
