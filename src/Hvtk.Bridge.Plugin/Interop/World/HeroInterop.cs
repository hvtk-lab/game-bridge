using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using HeroRecord = COAEICEFHJA;
using HeroKind = GCGMAMKECGM;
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
        EmptyAsNull(hero.State()?.StateFactionId()) ?? EmptyAsNull(hero.PrimaryFactionId()) ?? EmptyAsNull(hero.SecondaryFactionId());

    public static bool IsInPlayerCircle(HeroSnapshot hero, string? playerFaction, string playerId) =>
        (playerFaction != null && hero.FactionId == playerFaction) ||
        hero.NativeSocial?.Bonds?.Sworn?.Contains(playerId) == true ||
        hero.NativeSocial?.Bonds?.Romance?.ContainsKey(playerId) == true ||
        hero.NativeSocial?.Bonds?.Spouse?.Contains(playerId) == true ||
        Condition(hero.HeroId, "4/家将/3/0/0/") || Condition(hero.HeroId, "4/配偶之外的亲属/3/0/0/");

    public string Name(HeroRecord hero) =>
        EmptyAsNull(hero.DisplayName(false, false)) ??
        EmptyAsNull(metadata.Heroes.GetValueOrDefault(hero.NativeId())?.Name) ?? hero.NativeId();

    public static bool Eligible(HeroRecord? hero) =>
        hero?.State()?.IsShown() == true &&
        hero.Kind() is HeroKind.Adviser or HeroKind.General or HeroKind.Commander
            or HeroKind.NewHero or HeroKind.RandomHero or HeroKind.Han;

    /// <summary>
    /// Shared active-hero predicate used by both DayTick capture and pre-repair identity fencing (M2 F1 R2a).
    /// Excludes deceased/UnShow/captive records without triggering full social capture.
    /// </summary>
    public static bool IsActiveHero(string id, string playerId) =>
        IsActiveHeroRecord(WorldInterop.FindHero(id), id, playerId);

    private static bool IsActiveHeroRecord(HeroRecord? hero, string id, string playerId) =>
        hero != null && (id == playerId || (Eligible(hero) && !Condition(id, "3/NPC被俘虏/=/是/3/0/0/")));

    public void BeginSocialCapture(int gameDay) => bonds.BeginCapture(gameDay);
    public void EndSocialCapture() => bonds.EndCapture();

    public HeroSnapshot? Snapshot(string id, string playerId)
    {
        var hero = WorldInterop.FindHero(id);
        if (hero == null || !IsActiveHeroRecord(hero, id, playerId))
            return null;

        var baseline = metadata.Heroes.GetValueOrDefault(id);
        var city = EmptyAsNull(hero.CurrentCityId()) ?? EmptyAsNull(hero.State()?.StateCityId());
        var traits = new List<string>();
        var nativeTraits = hero.Traits();
        if (nativeTraits != null)
            for (var i = 0; i < nativeTraits.Count; i++)
                if (nativeTraits[i] is { } trait)
                    traits.Add(trait.TraitKindName());
        var nativeSocial = bonds.CaptureSocial(hero, baseline, playerId,
            nativeTraits == null ? null : traits);
        var playerMetrics = LegacyPlayerMetrics.Resolve(id, playerId, nativeSocial, hero, Read);
        var birth = BirthYear(hero);
        return new HeroSnapshot
        {
            HeroId = id,
            Name = Name(hero),
            FactionId = Faction(hero),
            CityId = city,
            ProvinceId = city == null ? null : metadata.Provinces.GetValueOrDefault(city),
            NativePlayerMetrics = playerMetrics,
            Gender = baseline?.Gender ?? (Condition(id, "3/NPC性别/=/女/3/0/0/") ? HeroGender.FEMALE : HeroGender.UNKNOWN),
            Age = birth.HasValue ? Math.Max(0, hero.Age(false)) : null,
            Traits = traits,
            Stats = baseline?.Stats ?? new HeroStats(Leadership: Math.Max(0, hero.Leadership())),
            IsCivil = hero.Kind() == HeroKind.Adviser || baseline?.IsCivil == true,
            Merit = Math.Max(0, hero.Merit(false)),
            HistoricalAffinity = baseline?.HistoricalAffinity ?? new Dictionary<string, int>(),
            NativeSocial = nativeSocial,
        };
    }

    /// <summary>
    /// Display names for real partners referenced by captured heroes, family observations,
    /// clans, or the player's household that are outside the active simulation roster.
    /// Roster names win on the server; entries that cannot be named are omitted.
    /// </summary>
    public IReadOnlyDictionary<string, string>? ReferencedNames(
        IReadOnlyList<HeroSnapshot> heroes,
        IReadOnlyDictionary<string, NativeClanSnapshot>? scenarioClans = null,
        IReadOnlyDictionary<string, NativeClanSnapshot>? liveClans = null,
        NativeHouseholdSnapshot? playerHousehold = null)
    {
        var roster = heroes.Select(hero => hero.HeroId).ToHashSet(StringComparer.Ordinal);
        var referenced = new SortedSet<string>(StringComparer.Ordinal);

        void AddFamily(NativeFamilySnapshot? family)
        {
            if (family == null) return;
            if (family.Fathers != null) referenced.UnionWith(family.Fathers);
            if (family.Mothers != null) referenced.UnionWith(family.Mothers);
            if (family.Children != null) referenced.UnionWith(family.Children);
            if (family.Siblings != null) referenced.UnionWith(family.Siblings.Keys);
        }

        void AddClans(IReadOnlyDictionary<string, NativeClanSnapshot>? clans)
        {
            if (clans == null) return;
            foreach (var clan in clans.Values)
            {
                if (!string.IsNullOrWhiteSpace(clan.HeadHeroId))
                    referenced.Add(clan.HeadHeroId);
                if (clan.MemberHeroIds != null)
                    referenced.UnionWith(clan.MemberHeroIds);
            }
        }

        foreach (var hero in heroes)
        {
            if (hero.NativeSocial is { } social)
            {
                if (social.OutgoingLevels != null)
                    referenced.UnionWith(social.OutgoingLevels.Keys);
                if (social.Bonds is { } bonds)
                {
                    if (bonds.Sworn != null) referenced.UnionWith(bonds.Sworn);
                    if (bonds.Romance != null) referenced.UnionWith(bonds.Romance.Keys);
                    if (bonds.Spouse != null) referenced.UnionWith(bonds.Spouse);
                }
                AddFamily(social.ScenarioFamily);
                AddFamily(social.LiveFamily);
            }
        }
        AddClans(scenarioClans);
        AddClans(liveClans);
        if (playerHousehold != null)
        {
            if (!string.IsNullOrWhiteSpace(playerHousehold.PrincipalHeroId))
                referenced.Add(playerHousehold.PrincipalHeroId);
            if (playerHousehold.RetainerHeroIds != null)
                referenced.UnionWith(playerHousehold.RetainerHeroIds);
            if (playerHousehold.BorrowedRetainerHeroIds != null)
                referenced.UnionWith(playerHousehold.BorrowedRetainerHeroIds);
        }

        Dictionary<string, string>? names = null;
        foreach (var id in referenced)
        {
            if (roster.Contains(id) || string.IsNullOrWhiteSpace(id) || id.StartsWith("placeholder:", StringComparison.Ordinal))
                continue;
            var name = WorldInterop.FindHero(id) is { } referencedHero
                ? Name(referencedHero)
                : EmptyAsNull(metadata.Heroes.GetValueOrDefault(id)?.Name);
            if (!string.IsNullOrWhiteSpace(name))
                (names ??= new Dictionary<string, string>(StringComparer.Ordinal))[id] = name;
        }
        return names;
    }

    /// <summary>
    /// Classifies native world roster <c>Death</c> records into regular deceased candidates and
    /// pre-birth deaths (<c>birthYear &gt; gameYear</c>) in a single roster scan (M2 F2a).
    /// Returns <see langword="null"/> when roster coverage is unavailable.
    /// </summary>
    public HeroDeathClassification? ClassifyDeaths(
        int gameYear,
        IReadOnlySet<string>? activeHeroIds = null,
        Action<string>? warn = null)
    {
        if (!WorldInterop.HasRoster)
            return null;
        return HeroLifecycleClassifier.Classify(
            gameYear,
            WorldInterop.RosterIds,
            id => WorldInterop.FindHero(id)?.State()?.IsDead() == true,
            id => WorldInterop.FindHero(id) is { } hero && hero.BirthYear() > 0 ? hero.BirthYear() : null,
            id => metadata.Heroes.TryGetValue(id, out var baseline) && baseline.BirthYear > 0 ? baseline.BirthYear : null,
            activeHeroIds,
            warn);
    }

    /// <summary>
    /// Hero IDs in the native world roster explicitly marked deceased (<c>DODGGDOMKIB.Death</c>).
    /// Keeps prisoners, unborn/unfound heroes, and transient snapshot failures distinct from death.
    /// </summary>
    public IReadOnlyList<string>? DeceasedHeroIds()
    {
        if (!WorldInterop.HasRoster)
            return null;
        var deceased = new List<string>();
        foreach (var id in WorldInterop.RosterIds())
        {
            if (WorldInterop.FindHero(id)?.State()?.IsDead() == true)
                deceased.Add(id);
        }
        deceased.Sort(StringComparer.Ordinal);
        return deceased;
    }

    internal static bool IsNativePlayerSpouse(string id) =>
        Condition(id, "4/正室/3/0/0/") || Condition(id, "4/侧室/3/0/0/");

    internal static bool IsNativePlayerLover(string id) =>
        Condition(id, "4/恋人/3/0/0/") || Condition(id, "4/情人/3/0/0/");

    internal int? BirthYear(HeroRecord hero)
    {
        if (hero.BirthYear() > 0)
            return hero.BirthYear();
        if (metadata.Heroes.TryGetValue(hero.NativeId(), out var baseline) && baseline.BirthYear > 0)
            return baseline.BirthYear;
        return null;
    }

    private static bool Condition(string id, string expression) =>
        NativeWorldBindings.CheckCondition(expression, GameEventKind.Other, id, "");

    private static string? EmptyAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // These fields and mutators back the installed build's four player relation counters.
    public static RelationMetrics Read(HeroRecord npc, string playerId) =>
        new(npc.Favor(playerId), npc.Respect(), npc.Gratitude(), npc.Approval());

    // DevTools probes on Steam build 27142855 confirmed the four native
    // setters are independent (no cross-metric Favor side effect) and that
    // adjust=true applies Social Effects scaling and runs the native stage
    // check/banner. Production commands now pass adjust=true directly
    // without the obsolete residualFavor compensation.
    public static void Apply(HeroRecord npc, string playerId, RelationMetrics delta) =>
        ApplyDirect(npc, delta, adjust: true);

    public static void ApplyDirect(HeroRecord npc, RelationMetrics delta, bool adjust)
    {
        if (delta.Favor != 0)
            npc.AddFavor(delta.Favor, adjust);
        if (delta.Respect != 0)
            npc.AddRespect(delta.Respect, adjust);
        if (delta.Gratitude != 0)
            npc.AddGratitude(delta.Gratitude, adjust);
        if (delta.Approval != 0)
            npc.AddApproval(delta.Approval, adjust);
    }

    public static MetricProbeSnapshot ReadProbeSnapshot(HeroRecord npc, string playerId)
    {
        var metrics = Read(npc, playerId);
        int? stageCode = null;
        int? playerLevel = null;
        string? displayedType = null;
        try { stageCode = npc.RelationStageCode(); } catch { /* unavailable */ }
        try { playerLevel = npc.PlayerRelationLevel(); } catch { /* unavailable */ }
        try { displayedType = EmptyAsNull(npc.DisplayedRelationType()); } catch { /* unavailable */ }
        return new MetricProbeSnapshot(metrics, stageCode, playerLevel, displayedType);
    }

    public static DevToolsProfileLimits? ReadProfileLimits(HeroRecord npc)
    {
        try
        {
            return new DevToolsProfileLimits(
                npc.RespectCap(),
                npc.GratitudeCap(),
                npc.ApprovalCap(),
                npc.SocialEffectsPercent());
        }
        catch
        {
            return null;
        }
    }
}

internal sealed record PlayerHandle(HeroRecord Native)
{
    public string Id => Native.NativeId();
    public IntPtr Pointer => Native.Pointer;
    public bool HasState => Native.State() != null;
    public string? Faction => HeroInterop.Faction(Native);
}
