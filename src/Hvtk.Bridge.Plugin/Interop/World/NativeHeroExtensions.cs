using HeroRecord = COAEICEFHJA;
using BondState = DCPAPDEEPKC;
using NativeRelationKind = NOEGKGAGHIA;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeHeroExtensions
{
    public static string NativeId(this HeroRecord hero) => hero.GNBJMIDPNMF;

    public static BondState State(this HeroRecord hero) => hero.AMPFPDCFKML;

    public static int Favor(this HeroRecord hero, string otherId) => hero.AEGOGDEFHJD(otherId);

    public static NativeRelationKind RelationKind(this HeroRecord hero, string otherId, ref int score) =>
        hero.AEGOGDEFHJD(otherId, ref score);
}
