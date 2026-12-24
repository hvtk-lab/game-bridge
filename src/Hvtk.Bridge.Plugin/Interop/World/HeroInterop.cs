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
        EmptyAsNull(hero.State()?.StateFactionId()) ?? EmptyAsNull(hero.PrimaryFactionId()) ?? EmptyAsNull(hero.SecondaryFactionId());

    public static bool IsInPlayerCircle(HeroSnapshot hero, string? playerFaction) =>
        (playerFaction != null && hero.FactionId == playerFaction) ||
        hero.PlayerRelation is HeroRelationType.SPOUSE or HeroRelationType.LOVER or HeroRelationType.SWORN_BOND
            or HeroRelationType.FATHER or HeroRelationType.MOTHER or HeroRelationType.CHILDREN
            or HeroRelationType.BROTHER or HeroRelationType.SISTER ||
        Condition(hero.HeroId, "4/家将/3/0/0/") || Condition(hero.HeroId, "4/配偶之外的亲属/3/0/0/");

    public string Name(HeroRecord hero) =>
        EmptyAsNull(hero.DisplayName(false, false)) ??
        EmptyAsNull(metadata.Heroes.GetValueOrDefault(hero.NativeId())?.Name) ?? hero.NativeId();

    public static bool Eligible(HeroRecord? hero) =>
        hero?.State()?.IsShown() == true &&
        hero.Kind() is HeroKind.Adviser or HeroKind.General or HeroKind.Commander
            or HeroKind.NewHero or HeroKind.RandomHero or HeroKind.Han;

    public void BeginSocialCapture(int gameDay) => bonds.BeginCapture(gameDay);
    public void EndSocialCapture() => bonds.EndCapture();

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
            else if (playerRelation == HeroRelationType.STRANGER && hero.IsHostileTo(playerId))
                playerRelation = HeroRelationType.HOSTILE;
            if (playerRelation != HeroRelationType.STRANGER)
                relations[playerId] = playerRelation;
        }

        var city = EmptyAsNull(hero.CurrentCityId()) ?? EmptyAsNull(hero.State()?.StateCityId());
        var traits = new List<string>();
        var nativeTraits = hero.Traits();
        if (nativeTraits != null)
            for (var i = 0; i < nativeTraits.Count; i++)
                if (nativeTraits[i] is { } trait)
                    traits.Add(trait.TraitKindName());
        var nativeSocial = bonds.CaptureSocial(hero, baseline, playerId, playerRelation,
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
            PlayerRelation = playerRelation,
            Gender = baseline?.Gender ?? (Condition(id, "3/NPC性别/=/女/3/0/0/") ? HeroGender.FEMALE : HeroGender.UNKNOWN),
            Age = birth.HasValue ? Math.Max(0, hero.Age(false)) : null,
            Traits = traits,
            Stats = baseline?.Stats ?? new HeroStats(Leadership: Math.Max(0, hero.Leadership())),
            IsCivil = hero.Kind() == HeroKind.Adviser || baseline?.IsCivil == true,
            Merit = Math.Max(0, hero.Merit(false)),
            NativeRelations = relations,
            HistoricalAffinity = baseline?.HistoricalAffinity ?? new Dictionary<string, int>(),
            NativeSocial = nativeSocial,
        };
    }

    /// <summary>
    /// Display names for partners referenced by the captured heroes but not
    /// part of the captured roster (directory outside the roster). Roster
    /// names win on the server; entries that cannot be named are omitted.
    /// </summary>
    public IReadOnlyDictionary<string, string>? ReferencedNames(IReadOnlyList<HeroSnapshot> heroes)
    {
        var roster = heroes.Select(hero => hero.HeroId).ToHashSet(StringComparer.Ordinal);
        var referenced = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var hero in heroes)
        {
            foreach (var partner in hero.NativeRelations.Keys)
                referenced.Add(partner);
            if (hero.NativeSocial is { } social)
            {
                if (social.OutgoingLevels != null)
                    referenced.UnionWith(social.OutgoingLevels.Keys);
                if (social.SpecialRelations != null)
                    referenced.UnionWith(social.SpecialRelations.Keys);
            }
        }

        Dictionary<string, string>? names = null;
        foreach (var id in referenced)
        {
            if (roster.Contains(id) || string.IsNullOrWhiteSpace(id))
                continue;
            var name = WorldInterop.FindHero(id) is { } referencedHero
                ? Name(referencedHero)
                : EmptyAsNull(metadata.Heroes.GetValueOrDefault(id)?.Name);
            if (!string.IsNullOrWhiteSpace(name))
                (names ??= new Dictionary<string, string>(StringComparer.Ordinal))[id] = name;
        }
        return names;
    }

    // Legacy fields stay for older consumers only. Prefer the verified
    // atomic read; the fallback read fills the legacy field alone and its
    // zeros on failure must never be mistaken for an observation (the
    // omitted/wire playerRelationship is the failure signal).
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

    public static void Apply(HeroRecord npc, string playerId, RelationMetrics delta) =>
        Apply(npc, playerId, delta, adjust: false);

    // The native setters take an adjust flag the game itself passes both
    // ways depending on the call site; it affects adjustment and the
    // stage check. Production commands keep the historical false and
    // compensate Favor when secondary counters move it.
    public static void Apply(HeroRecord npc, string playerId, RelationMetrics delta, bool adjust)
    {
        var originalFavor = npc.Favor(playerId);
        if (delta.Respect != 0)
            npc.AddRespect(delta.Respect, adjust);
        if (delta.Gratitude != 0)
            npc.AddGratitude(delta.Gratitude, adjust);
        if (delta.Approval != 0)
            npc.AddApproval(delta.Approval, adjust);

        var residualFavor = delta.Favor - (npc.Favor(playerId) - originalFavor);
        if (residualFavor != 0)
            npc.AddFavor(residualFavor, adjust);
    }

    // Devtools probe path: invoke only the requested non-zero native
    // setters directly without Favor compensation so cross-metric side
    // effects of Respect/Gratitude/Approval can be observed cleanly.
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
