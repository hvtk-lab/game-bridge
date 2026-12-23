using System.Reflection;
using HeroKind = GCGMAMKECGM;
using NativeTrait = AFGGFMAGIPN;
using NativeHeroStatus = DODGGDOMKIB;
using HeroRecord = COAEICEFHJA;
using BondState = DCPAPDEEPKC;
using NativeRelationKind = NOEGKGAGHIA;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeHeroBindings
{
    public static string NativeId(this HeroRecord hero) => hero.GNBJMIDPNMF;

    public static BondState State(this HeroRecord hero) => hero.AMPFPDCFKML;

    public static int Favor(this HeroRecord hero, string otherId) => hero.AEGOGDEFHJD(otherId);

    public static NativeRelationKind RelationKind(this HeroRecord hero, string otherId, ref int score) =>
        hero.AEGOGDEFHJD(otherId, ref score);

    public static string StateFactionId(this BondState state) => state.FCCCAEMCIEL;
    public static string PrimaryFactionId(this HeroRecord hero) => hero.GPNPGELJFAB;
    public static string SecondaryFactionId(this HeroRecord hero) => hero.BBNKDAGGIIO;
    public static string DisplayName(this HeroRecord hero, bool first, bool second) => hero.JMJGHPPALCM(first, second);
    public static bool IsShown(this BondState state) => state.PAEABACMIMN == NativeHeroStatus.Show;
    public static string StatusName(this BondState state) => state.PAEABACMIMN.ToString();
    public static HeroKind Kind(this HeroRecord hero) => hero.DEDODPGACMI;
    public static bool IsHostileTo(this HeroRecord hero, string otherId) => hero.KADGIEPFBMH(otherId);
    public static int SpousePosition(this HeroRecord hero, string otherId) => hero.KKOJJNOMPCC(otherId);
    public static string CurrentCityId(this HeroRecord hero) => hero.HJPIPJEAJIM();
    public static string StateCityId(this BondState state) => state.KMDAECMHDBM;
    public static Il2CppSystem.Collections.Generic.List<NativeTrait> Traits(this HeroRecord hero) => hero.AKIHAODPMLE;
    public static string TraitKindName(this NativeTrait trait) => trait.DEDODPGACMI.ToString();
    public static int Age(this HeroRecord hero, bool option) => hero.OEGMGBBFGDB(option);
    public static int Leadership(this HeroRecord hero) => hero.OELHLPGOJDB();
    public static int Merit(this HeroRecord hero, bool option) => hero.BEJNOOICAJO(option);
    public static int BirthYear(this HeroRecord hero) => hero.OEPFNMMMPOI;
    public static int Respect(this HeroRecord hero) => hero.CKPOBNJJCOL;
    public static int Gratitude(this HeroRecord hero) => hero.FFNKNEOPCEI;
    public static int Approval(this HeroRecord hero) => hero.LEGJPLMMDKJ;
    public static void AddRespect(this HeroRecord hero, int delta) => hero.DMKBMLDFPNF(delta, false);
    public static void AddGratitude(this HeroRecord hero, int delta) => hero.DIDALFKPLKP(delta, false);
    public static void AddApproval(this HeroRecord hero, int delta) => hero.BNFCIGPNOKO(delta, false);
    public static void AddFavor(this HeroRecord hero, int delta) => hero.NNFFLLGBNGB(0f, delta, false);

    public static PropertyInfo? RelationStageProperty() => typeof(HeroRecord).GetProperty("EIFHBOLCBLH");

    // Player-pair reads used by the Officer List / hero panel: the no-arg
    // overload resolves the displayed level toward the player, and the
    // string overload returns the total score toward that hero. Both are
    // hypotheses from the surveyed build's call sites; verify against the
    // live worksheet before trusting them on a new build.
    public static int PlayerRelationLevel(this HeroRecord hero) => hero.DDJGFAPIKFN();
    public static int TotalScore(this HeroRecord hero, string otherId) => hero.KKOJJNOMPCC(otherId);

    public static int RelationStageCode(this HeroRecord hero)
    {
        var property = RelationStageProperty();
        var value = property?.GetValue(hero) ?? throw new InvalidOperationException("Relation stage unavailable.");
        return Convert.ToInt32(value);
    }

    public static Il2CppSystem.Collections.Generic.Dictionary<string, int> SwornBonds(this BondState state) => state.CBNFNNLDMML;
    public static Il2CppSystem.Collections.Generic.Dictionary<string, int> SpouseBonds(this BondState state) => state.MMLDBKMOPMP;
    public static Il2CppSystem.Collections.Generic.Dictionary<string, int> RelationLevels(this BondState state) => state.CDGIJNJECOF;
    public static Il2CppSystem.Collections.Generic.List<string> SpouseList(this BondState state) => state.DNHEHPOACFA;
    public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int> RelationTierDefinitions(this BondState state) =>
        state.BGJEFHOKDCC;
    public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int> RelationTierScores(this BondState state) =>
        state.ILJFHKOMGJA;
}
