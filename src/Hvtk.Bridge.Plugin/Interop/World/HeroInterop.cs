using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using HeroRecord = COAEICEFHJA;
using HeroKind = GCGMAMKECGM;
using NativeRelationKind = NOEGKGAGHIA;
using GameEventKind = ICOAFCDEMMP;

namespace Hvtk.Bridge.Game.Interop.World;

internal sealed class HeroInterop
{
    private readonly GameMetadata metadata;
    private readonly BondInterop bonds;

    public HeroInterop(GameMetadata metadata, BondInterop bonds)
    {
        this.metadata = metadata;
        this.bonds = bonds;
    }

    public static string? Faction(HeroRecord hero) =>
        EmptyAsNull(hero.State()?.FCCCAEMCIEL) ?? EmptyAsNull(hero.GPNPGELJFAB) ?? EmptyAsNull(hero.BBNKDAGGIIO);

    public static bool IsInPlayerCircle(HeroSnapshot hero, string? playerFaction) =>
        (playerFaction != null && hero.FactionId == playerFaction) ||
        hero.PlayerRelation is HeroRelationType.SPOUSE or HeroRelationType.LOVER or HeroRelationType.SWORN_BOND
            or HeroRelationType.FATHER or HeroRelationType.MOTHER or HeroRelationType.CHILDREN
            or HeroRelationType.BROTHER or HeroRelationType.SISTER ||
        Condition(hero.HeroId, "4/家将/3/0/0/") || Condition(hero.HeroId, "4/配偶之外的亲属/3/0/0/");

    public string Name(HeroRecord hero) =>
        EmptyAsNull(hero.JMJGHPPALCM(false, false)) ??
        EmptyAsNull(metadata.Heroes.GetValueOrDefault(hero.NativeId())?.Name) ?? hero.NativeId();

    public static bool Eligible(HeroRecord? hero) =>
        hero?.State()?.PAEABACMIMN == DODGGDOMKIB.Show &&
        hero.DEDODPGACMI is HeroKind.Adviser or HeroKind.General or HeroKind.Commander
            or HeroKind.NewHero or HeroKind.RandomHero or HeroKind.Han;

    public HeroSnapshot? Snapshot(string id, string playerId)
    {
        var hero = WorldInterop.FindHero(id);
        if (hero == null || (id != playerId && (!Eligible(hero) || Condition(id, "3/NPC被俘虏/=/是/3/0/0/"))))
            return null;

        var baseline = metadata.Heroes.GetValueOrDefault(id);
        var relations = bonds.Read(hero, baseline);
        var playerRelation = relations.GetValueOrDefault(playerId, HeroRelationType.STRANGER);
        if (id != playerId)
        {
            if (IsNativePlayerSpouse(id))
                playerRelation = HeroRelationType.SPOUSE;
            else if (Condition(id, "4/义兄弟/3/0/0/") ||
                (playerRelation != HeroRelationType.SPOUSE && IsNativePlayerBrother(hero, playerId)))
                playerRelation = HeroRelationType.SWORN_BOND;
            else if (IsNativePlayerLover(id))
                playerRelation = HeroRelationType.LOVER;
            else if (playerRelation == HeroRelationType.STRANGER && hero.KADGIEPFBMH(playerId))
                playerRelation = HeroRelationType.HOSTILE;
            if (playerRelation != HeroRelationType.STRANGER)
                relations[playerId] = playerRelation;
        }

        var city = EmptyAsNull(hero.HJPIPJEAJIM()) ?? EmptyAsNull(hero.State()?.KMDAECMHDBM);
        var traits = new List<string>();
        if (hero.AKIHAODPMLE is { } nativeTraits)
            for (var i = 0; i < nativeTraits.Count; i++)
                if (nativeTraits[i] is { } trait)
                    traits.Add(trait.DEDODPGACMI.ToString());
        var birth = BirthYear(hero);
        return new HeroSnapshot
        {
            HeroId = id,
            Name = Name(hero),
            FactionId = Faction(hero),
            CityId = city,
            ProvinceId = city == null ? null : metadata.Provinces.GetValueOrDefault(city),
            NativePlayerMetrics = id == playerId ? new RelationMetrics() : Read(hero, playerId),
            PlayerRelation = playerRelation,
            Gender = baseline?.Gender ?? (Condition(id, "3/NPC性别/=/女/3/0/0/") ? HeroGender.FEMALE : HeroGender.UNKNOWN),
            Age = birth.HasValue ? Math.Max(0, hero.OEGMGBBFGDB(false)) : null,
            Traits = traits,
            Stats = baseline?.Stats ?? new HeroStats(Leadership: Math.Max(0, hero.OELHLPGOJDB())),
            IsCivil = hero.DEDODPGACMI == HeroKind.Adviser || baseline?.IsCivil == true,
            Merit = Math.Max(0, hero.BEJNOOICAJO(false)),
            NativeRelations = relations,
            HistoricalAffinity = baseline?.HistoricalAffinity ?? new Dictionary<string, int>(),
        };
    }

    internal static bool IsNativePlayerSpouse(string id) =>
        Condition(id, "4/正室/3/0/0/") || Condition(id, "4/侧室/3/0/0/");

    internal static bool IsNativePlayerLover(string id) =>
        Condition(id, "4/恋人/3/0/0/") || Condition(id, "4/情人/3/0/0/");

    private static bool IsNativePlayerBrother(HeroRecord hero, string playerId)
    {
        var value = 0;
        if (hero.RelationKind(playerId, ref value) == NativeRelationKind.Brothership)
            return true;

        var player = WorldInterop.Player?.Native;
        value = 0;
        return player?.NativeId() == playerId &&
            player.RelationKind(hero.NativeId(), ref value) == NativeRelationKind.Brothership;
    }

    internal int? BirthYear(HeroRecord hero)
    {
        if (hero.OEPFNMMMPOI > 0)
            return hero.OEPFNMMMPOI;
        if (metadata.Heroes.TryGetValue(hero.NativeId(), out var baseline) && baseline.BirthYear > 0)
            return baseline.BirthYear;
        return null;
    }

    private static bool Condition(string id, string expression) =>
        CNEEFPNMABM.AEALBPBCFNL(expression, GameEventKind.Other, id, "");

    private static string? EmptyAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // These fields and mutators back the installed build's four player relation counters.
    public static RelationMetrics Read(HeroRecord npc, string playerId) =>
        new(npc.Favor(playerId), npc.CKPOBNJJCOL, npc.FFNKNEOPCEI, npc.LEGJPLMMDKJ);

    public static void Apply(HeroRecord npc, string playerId, RelationMetrics delta)
    {
        var originalFavor = npc.Favor(playerId);
        if (delta.Respect != 0)
            npc.DMKBMLDFPNF(delta.Respect, false);
        if (delta.Gratitude != 0)
            npc.DIDALFKPLKP(delta.Gratitude, false);
        if (delta.Approval != 0)
            npc.BNFCIGPNOKO(delta.Approval, false);

        var residualFavor = delta.Favor - (npc.Favor(playerId) - originalFavor);
        if (residualFavor != 0)
            npc.NNFFLLGBNGB(0f, residualFavor, false);
    }
}

internal sealed record PlayerHandle(HeroRecord Native)
{
    public string Id => Native.NativeId();
    public IntPtr Pointer => Native.Pointer;
    public bool HasState => Native.State() != null;
    public string? Faction => HeroInterop.Faction(Native);
}
