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

    public static string? FatherId(this HeroRecord hero) => hero.GFLAPCGOHMM;
    public static string? MotherId(this HeroRecord hero) => hero.PPGAGIAPNOE;
    public static IEnumerable<string>? ChildIds(this HeroRecord hero) => FamilyKeys(hero.DLPNFPNPEHG);
    public static IEnumerable<string>? SiblingIds(this HeroRecord hero) => FamilyKeys(hero.FBEGOHJCMHH);

    private static IEnumerable<string>? FamilyKeys(Il2CppSystem.Collections.Generic.Dictionary<string, int>? relatives)
    {
        if (relatives == null) return null;
        var ids = new List<string>(relatives.Count);
        foreach (var entry in relatives) ids.Add(entry.Key);
        return ids;
    }

    public static BondState State(this HeroRecord hero) => hero.AMPFPDCFKML;

    public static int Favor(this HeroRecord hero, string otherId) => hero.AEGOGDEFHJD(otherId);

    public static NativeRelationKind RelationKind(this HeroRecord hero, string otherId, ref int score) =>
        hero.AEGOGDEFHJD(otherId, ref score);

    public static string StateFactionId(this BondState state) => state.FCCCAEMCIEL;
    public static string PrimaryFactionId(this HeroRecord hero) => hero.GPNPGELJFAB;
    public static string SecondaryFactionId(this HeroRecord hero) => hero.BBNKDAGGIIO;
    public static string DisplayName(this HeroRecord hero, bool first, bool second) => hero.JMJGHPPALCM(first, second);
    public static bool IsShown(this BondState state) => state.PAEABACMIMN == NativeHeroStatus.Show;
    public static bool IsDead(this BondState state) => state.PAEABACMIMN == NativeHeroStatus.Death;
    public static string StatusName(this BondState state) => state.PAEABACMIMN.ToString();
    public static HeroKind Kind(this HeroRecord hero) => hero.DEDODPGACMI;
    public static bool IsHostileTo(this HeroRecord hero, string otherId) => hero.KADGIEPFBMH(otherId);

    // Representative score toward another hero: resolves the directional
    // level entry and special memberships through a fixed value table
    // (negative for hostile pairs). The Officer List displays this value
    // directly; it is not the sum of the four player counters.
    public static int RepresentativeScore(this HeroRecord hero, string otherId) => hero.KKOJJNOMPCC(otherId);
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
    // Player profile reads. Only the opt-in local trace consumes these.
    public static int RespectCap(this HeroRecord hero) => hero.CPFAOBKGLLE();
    public static int GratitudeCap(this HeroRecord hero) => hero.CPHPMAMKDME();
    public static int ApprovalCap(this HeroRecord hero) => hero.CLOKFCKEGLD();
    public static int SocialEffectsPercent(this HeroRecord hero) => hero.EGEGPBDFLEL();
    public static int SocialPlayerStat(this HeroRecord player) => player.DPBOMEKBFCD();
    public static int CompatibilityDistanceTo(this HeroRecord hero, HeroRecord player) =>
        hero.MLEKKGKJLCM(player.ONLJOKLLFDP);
    public static bool HasFavorCapBonus(this HeroRecord hero) => hero.NDCPPOJGCEL;
    public static bool SameGenderAs(this HeroRecord hero, HeroRecord player) =>
        hero.IEPIBONNOID == player.IEPIBONNOID;
    public static bool IsSincere(this HeroRecord hero) => hero.LNKGAFJKMJI(LKEDAEPOHLI.Sincere);
    public static bool LikesFriends(this HeroRecord hero) => hero.LNKGAFJKMJI(LKEDAEPOHLI.LikeFriends);
    public static bool CautiousWithFriends(this HeroRecord hero) => hero.LNKGAFJKMJI(LKEDAEPOHLI.CautiousFriends);

    public static void AddRespect(this HeroRecord hero, int delta) => hero.AddRespect(delta, false);
    public static void AddRespect(this HeroRecord hero, int delta, bool adjust) => hero.DMKBMLDFPNF(delta, adjust);
    public static void AddGratitude(this HeroRecord hero, int delta) => hero.AddGratitude(delta, false);
    public static void AddGratitude(this HeroRecord hero, int delta, bool adjust) => hero.DIDALFKPLKP(delta, adjust);
    public static void AddApproval(this HeroRecord hero, int delta) => hero.AddApproval(delta, false);
    public static void AddApproval(this HeroRecord hero, int delta, bool adjust) => hero.BNFCIGPNOKO(delta, adjust);
    public static void AddFavor(this HeroRecord hero, int delta) => hero.AddFavor(delta, false);
    public static void AddFavor(this HeroRecord hero, int delta, bool adjust) => hero.NNFFLLGBNGB(0f, delta, adjust);

    private static readonly PropertyInfo? StageProperty = typeof(HeroRecord).GetProperty("EIFHBOLCBLH");

    public static PropertyInfo? RelationStageProperty() => StageProperty;

    // Player-pair reads used by the Officer List: the no-arg overload
    // resolves the displayed level toward the player (the list renders it
    // parenthesized next to the type text), the string overload returns
    // the representative score displayed as the row total, and the type
    // resolver returns the localized progression label (diagnostics only —
    // contract type inference uses numeric stage, representative score,
    // metrics and normalized family roles in NativeRelationCodes).
    public static int PlayerRelationLevel(this HeroRecord hero) => hero.DDJGFAPIKFN();
    public static string DisplayedRelationType(this HeroRecord hero) => hero.DDADPOEFEJI();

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
