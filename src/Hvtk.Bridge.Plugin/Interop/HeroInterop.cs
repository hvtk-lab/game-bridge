using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop;

internal sealed class HeroInterop
{
    private readonly GameMetadata metadata;
    private readonly BondInterop bonds;

    public HeroInterop(GameMetadata metadata, BondInterop bonds)
    {
        this.metadata = metadata;
        this.bonds = bonds;
    }

    public static string? Faction(COAEICEFHJA hero) =>
        EmptyAsNull(hero.AMPFPDCFKML?.FCCCAEMCIEL) ?? EmptyAsNull(hero.GPNPGELJFAB) ?? EmptyAsNull(hero.BBNKDAGGIIO);

    public static bool IsInPlayerCircle(HeroSnapshot hero, string? playerFaction) =>
        (playerFaction != null && hero.FactionId == playerFaction) ||
        hero.PlayerRelation is HeroRelationType.SPOUSE or HeroRelationType.LOVER or HeroRelationType.SWORN_BOND
            or HeroRelationType.FATHER or HeroRelationType.MOTHER or HeroRelationType.CHILDREN
            or HeroRelationType.BROTHER or HeroRelationType.SISTER ||
        Condition(hero.HeroId, "4/家将/3/0/0/") || Condition(hero.HeroId, "4/配偶之外的亲属/3/0/0/");

    public string Name(COAEICEFHJA hero) =>
        EmptyAsNull(hero.JMJGHPPALCM(false, false)) ??
        EmptyAsNull(metadata.Heroes.GetValueOrDefault(hero.GNBJMIDPNMF)?.Name) ?? hero.GNBJMIDPNMF;

    public static bool Eligible(COAEICEFHJA? hero) =>
        hero?.AMPFPDCFKML?.PAEABACMIMN == DODGGDOMKIB.Show &&
        hero.DEDODPGACMI is GCGMAMKECGM.Adviser or GCGMAMKECGM.General or GCGMAMKECGM.Commander
            or GCGMAMKECGM.NewHero or GCGMAMKECGM.RandomHero or GCGMAMKECGM.Han;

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
            else if (Condition(id, "4/恋人/3/0/0/") || Condition(id, "4/情人/3/0/0/"))
                playerRelation = HeroRelationType.LOVER;
            else if (playerRelation == HeroRelationType.STRANGER && hero.KADGIEPFBMH(playerId))
                playerRelation = HeroRelationType.HOSTILE;
            if (playerRelation != HeroRelationType.STRANGER)
                relations[playerId] = playerRelation;
        }

        var city = EmptyAsNull(hero.HJPIPJEAJIM()) ?? EmptyAsNull(hero.AMPFPDCFKML?.KMDAECMHDBM);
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
            IsCivil = hero.DEDODPGACMI == GCGMAMKECGM.Adviser || baseline?.IsCivil == true,
            Merit = Math.Max(0, hero.BEJNOOICAJO(false)),
            NativeRelations = relations,
            HistoricalAffinity = baseline?.HistoricalAffinity ?? new Dictionary<string, int>(),
            NativeSocial = new NativeSocial(
                PlayerProgress: id == playerId ? null : PlayerProgress(hero, playerId),
                OutgoingLevels: bonds.ReadNativeLevels(hero),
                RolesByPartner: NativeSocialCapture.RolesFromRelations(relations, id)),
        };
    }

    public string? PartnerName(string id)
    {
        var hero = WorldInterop.FindHero(id);
        var name = hero != null ? Name(hero) : EmptyAsNull(metadata.Heroes.GetValueOrDefault(id)?.Name);
        return name == null || name == id ? null : name;
    }

    // Native stage, displayed level and total for this row against the player (Officer List reads).
    private static NativePlayerProgress? PlayerProgress(COAEICEFHJA hero, string playerId)
    {
        try
        {
            return new NativePlayerProgress(
                (int)hero.EIFHBOLCBLH,
                hero.DDJGFAPIKFN(),
                hero.KKOJJNOMPCC(playerId));
        }
        catch (Exception)
        {
            return null;
        }
    }

    internal static bool IsNativePlayerSpouse(string id) =>
        Condition(id, "4/正室/3/0/0/") || Condition(id, "4/侧室/3/0/0/");

    private static bool IsNativePlayerBrother(COAEICEFHJA hero, string playerId)
    {
        var value = 0;
        if (hero.AEGOGDEFHJD(playerId, ref value) == NOEGKGAGHIA.Brothership)
            return true;

        var player = WorldInterop.Player?.Native;
        value = 0;
        return player?.GNBJMIDPNMF == playerId &&
            player.AEGOGDEFHJD(hero.GNBJMIDPNMF, ref value) == NOEGKGAGHIA.Brothership;
    }

    internal int? BirthYear(COAEICEFHJA hero)
    {
        if (hero.OEPFNMMMPOI > 0)
            return hero.OEPFNMMMPOI;
        if (metadata.Heroes.TryGetValue(hero.GNBJMIDPNMF, out var baseline) && baseline.BirthYear > 0)
            return baseline.BirthYear;
        return null;
    }

    private static bool Condition(string id, string expression) =>
        CNEEFPNMABM.AEALBPBCFNL(expression, ICOAFCDEMMP.Other, id, "");

    private static string? EmptyAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // These fields and mutators back the installed build's four player relation counters.
    public static RelationMetrics Read(COAEICEFHJA npc, string playerId) =>
        new(npc.AEGOGDEFHJD(playerId), npc.CKPOBNJJCOL, npc.FFNKNEOPCEI, npc.LEGJPLMMDKJ);

    public static void Apply(COAEICEFHJA npc, string playerId, RelationMetrics delta)
    {
        var originalFavor = npc.AEGOGDEFHJD(playerId);
        if (delta.Respect != 0)
            npc.DMKBMLDFPNF(delta.Respect, false);
        if (delta.Gratitude != 0)
            npc.DIDALFKPLKP(delta.Gratitude, false);
        if (delta.Approval != 0)
            npc.BNFCIGPNOKO(delta.Approval, false);

        var residualFavor = delta.Favor - (npc.AEGOGDEFHJD(playerId) - originalFavor);
        if (residualFavor != 0)
            npc.NNFFLLGBNGB(0f, residualFavor, false);
    }
}

internal sealed record PlayerHandle(COAEICEFHJA Native)
{
    public string Id => Native.GNBJMIDPNMF;
    public IntPtr Pointer => Native.Pointer;
    public bool HasState => Native.AMPFPDCFKML != null;
    public string? Faction => HeroInterop.Faction(Native);
}
