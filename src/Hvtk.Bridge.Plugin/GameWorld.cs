using Hvtk.Bridge.Wire;
namespace Hvtk.Bridge.Game;

internal sealed class GameWorld
{
    private readonly GameMetadata metadata;
    private readonly NativeBonds bonds;

    public GameWorld(GameMetadata metadata)
    {
        this.metadata = metadata;
        bonds = new NativeBonds(metadata);
    }

    public static COAEICEFHJA? Player => FDJBDOAONLG.MLPIBOOODNN;

    public static GameDate? Date()
    {
        var year = FDJBDOAONLG.BPKIPEOHPLF();
        var month = FDJBDOAONLG.JMBMOLPLHEE();
        var day = FDJBDOAONLG.HEFHGCJOGCE();
        return year > 0 && month is >= 1 and <= 12 && day is >= 1 and <= 31 ? new GameDate(year, month, day) : null;
    }

    public CampaignRef? Campaign(COAEICEFHJA player, string scenarioOverride, string branch, out string missingIdentity)
    {
        var id = player.GNBJMIDPNMF;
        if (string.IsNullOrWhiteSpace(id))
        {
            missingIdentity = "player ID";
            return null;
        }
        var scenario = EmptyAsNull(scenarioOverride) ?? ScenarioId();
        if (scenario == null)
        {
            missingIdentity = "scenario ID";
            return null;
        }
        var birthYear = BirthYear(player);
        if (birthYear == null)
        {
            missingIdentity = "player birth year";
            return null;
        }
        missingIdentity = "";
        return new CampaignRef(id, scenario, Name(player), birthYear.Value, EmptyAsNull(branch));
    }

    private static string? ScenarioId() => EmptyAsNull(FDJBDOAONLG.MAFILNACDDD?.ICNMNMIAOIJ?.GNBJMIDPNMF);

    public static string? Faction(COAEICEFHJA hero) =>
        EmptyAsNull(hero.AMPFPDCFKML?.FCCCAEMCIEL) ?? EmptyAsNull(hero.GPNPGELJFAB) ?? EmptyAsNull(hero.BBNKDAGGIIO);

    public static bool IsInPlayerCircle(HeroSnapshot hero, string? playerFaction) =>
        (playerFaction != null && hero.FactionId == playerFaction) ||
        hero.PlayerRelation is HeroRelationType.SPOUSE or HeroRelationType.LOVER or HeroRelationType.SWORN_SIBLING
            or HeroRelationType.PARENT or HeroRelationType.CHILD or HeroRelationType.SIBLING ||
        Condition(hero.HeroId, "4/家将/3/0/0/") || Condition(hero.HeroId, "4/配偶之外的亲属/3/0/0/");

    public string Name(COAEICEFHJA hero) =>
        EmptyAsNull(hero.JMJGHPPALCM(false, false)) ??
        EmptyAsNull(metadata.Heroes.GetValueOrDefault(hero.GNBJMIDPNMF)?.Name) ?? hero.GNBJMIDPNMF;

    public static COAEICEFHJA? FindHero(string id) =>
        OOAOLFDEOIM.DBFAOPOHEEP is { } heroes && heroes.TryGetValue(id, out var hero) ? hero : null;

    public static List<string> RosterIds()
    {
        var ids = new List<string>();
        if (OOAOLFDEOIM.DBFAOPOHEEP is not { } heroes)
            return ids;
        foreach (var entry in heroes)
            if (!string.IsNullOrWhiteSpace(entry.Key))
                ids.Add(entry.Key);
        return ids;
    }

    public void BindBonds(IReadOnlyList<string> ids) => bonds.Discover(ids);

    public bool ApplyBond(COAEICEFHJA first, COAEICEFHJA second, HeroRelationType type) => bonds.Apply(first, second, type);

    public static bool Eligible(COAEICEFHJA? hero) =>
        hero?.AMPFPDCFKML?.PAEABACMIMN == DODGGDOMKIB.Show &&
        hero.DEDODPGACMI is GCGMAMKECGM.Adviser or GCGMAMKECGM.General or GCGMAMKECGM.Commander
            or GCGMAMKECGM.NewHero or GCGMAMKECGM.RandomHero or GCGMAMKECGM.Han;

    public HeroSnapshot? Snapshot(string id, string playerId)
    {
        var hero = FindHero(id);
        if (hero == null || (id != playerId && (!Eligible(hero) || Condition(id, "3/NPC被俘虏/=/是/3/0/0/"))))
            return null;

        var baseline = metadata.Heroes.GetValueOrDefault(id);
        var relations = bonds.Read(hero, baseline);
        var playerRelation = relations.GetValueOrDefault(playerId, HeroRelationType.STRANGER);
        if (id != playerId)
        {
            if (Condition(id, "4/正室/3/0/0/") || Condition(id, "4/侧室/3/0/0/"))
                playerRelation = HeroRelationType.SPOUSE;
            else if (Condition(id, "4/义兄弟/3/0/0/") ||
                (playerRelation != HeroRelationType.SPOUSE && IsNativePlayerBrother(hero, playerId)))
                playerRelation = HeroRelationType.SWORN_SIBLING;
            else if (Condition(id, "4/恋人/3/0/0/") || Condition(id, "4/情人/3/0/0/"))
                playerRelation = HeroRelationType.LOVER;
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
            NativePlayerMetrics = id == playerId ? new RelationMetrics() : NativeMetrics.Read(hero, playerId),
            PlayerRelation = playerRelation,
            Gender = baseline?.Gender ?? (Condition(id, "3/NPC性别/=/女/3/0/0/") ? HeroGender.FEMALE : HeroGender.UNKNOWN),
            Age = birth.HasValue ? Math.Max(0, hero.OEGMGBBFGDB(false)) : null,
            Traits = traits,
            Stats = baseline?.Stats ?? new HeroStats(Leadership: Math.Max(0, hero.OELHLPGOJDB())),
            IsCivil = hero.DEDODPGACMI == GCGMAMKECGM.Adviser || baseline?.IsCivil == true,
            Merit = Math.Max(0, hero.BEJNOOICAJO(false)),
            NativeRelations = relations,
            HistoricalAffinity = baseline?.HistoricalAffinity ?? new Dictionary<string, int>(),
        };
    }

    private static bool IsNativePlayerBrother(COAEICEFHJA hero, string playerId)
    {
        var value = 0;
        if (hero.AEGOGDEFHJD(playerId, ref value) == NOEGKGAGHIA.Brothership)
            return true;

        var player = Player;
        value = 0;
        return player?.GNBJMIDPNMF == playerId &&
            player.AEGOGDEFHJD(hero.GNBJMIDPNMF, ref value) == NOEGKGAGHIA.Brothership;
    }

    private int? BirthYear(COAEICEFHJA hero)
    {
        if (hero.OEPFNMMMPOI > 0)
            return hero.OEPFNMMMPOI;
        if (metadata.Heroes.TryGetValue(hero.GNBJMIDPNMF, out var baseline) && baseline.BirthYear > 0)
            return baseline.BirthYear;
        return null;
    }

    public static bool CanShowSocialUi() =>
        Player != null && !ConversationCtrl.IsOpened() && !De_Controller.m_isInDebate && Wa_Controller.m_warInfo == null;

    private static bool Condition(string id, string expression) =>
        CNEEFPNMABM.AEALBPBCFNL(expression, ICOAFCDEMMP.Other, id, "");

    private static string? EmptyAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
