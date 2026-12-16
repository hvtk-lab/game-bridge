using Hvtk.Bridge.Game.Capture;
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
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
