using Hvtk.Bridge.Wire;
using System.Reflection;
using static Hvtk.Bridge.Game.Interop.Bonds.NativeBondEntryBindings;
using NativeList = Il2CppSystem.Collections.Generic.List<string>;
using NativeDict = Il2CppSystem.Collections.Generic.Dictionary<string, int>;
using NativeBondList = Il2CppSystem.Collections.Generic.List<BLMMJJOKCIG>;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Game.Interop.World;

using HeroRecord = COAEICEFHJA;
using BondState = DCPAPDEEPKC;
using NativeRelationKind = NOEGKGAGHIA;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal sealed class BondInterop
{
    private const int MaxSamples = 12;
    // Spouse candidates can mirror each other on the first samples and on
    // kin negatives, so spouse discovery scores more positives and all
    // non-spouse relations as negatives to find a separating signal.
    private const int SpouseMaxSamples = 48;
    private static readonly Type[] StatePropertyTypes = { typeof(NativeList), typeof(NativeDict) };

    private readonly GameMetadata metadata;
    private readonly Dictionary<string, BondRepairVerifier.Progress> repairProgress = new(StringComparer.Ordinal);
    private readonly SocialDiagnostics diagnostics = new();

    private Binding? sworn;
    private Binding? spouses;
    private PropertyInfo? relationLevels;

    private sealed record Binding(PropertyInfo? State, PropertyInfo? Hero, PropertyInfo? SecondaryState = null);

    public BondBindingHealth? SwornHealth { get; private set; }
    public BondBindingHealth? SpouseHealth { get; private set; }
    public BondBindingHealth? RelationLevelHealth { get; private set; }

    public BondInterop(GameMetadata metadata) => this.metadata = metadata;

    public void ResetRepairProgress() => repairProgress.Clear();

    public void BeginCapture(int gameDay) => diagnostics.Begin(gameDay);
    public void EndCapture() => diagnostics.End();

    [System.Diagnostics.Conditional("HVTK_ROSTER_TRACE")]
    public void TraceMetrics(HeroRecord npc, string player, AdjustRelationMetrics command, string phase) =>
        diagnostics.ObserveMetrics(npc, player, command, phase);

    public void Discover(IReadOnlyList<string> heroIds, Action<string>? log = null)
    {
        ResetRepairProgress();
        diagnostics.Reset(log);
        sworn = Find(SpecialRelationType.SWORN_BOND, heroIds, null, log, out var swornHealth);
        SwornHealth = swornHealth;
        spouses = Find(SpecialRelationType.SPOUSE, heroIds, sworn, log, out var spouseHealth);
        SpouseHealth = spouseHealth;
        relationLevels = FindRelationLevels(heroIds, sworn, spouses, log, out var levelHealth);
        RelationLevelHealth = levelHealth;
    }

    private Binding Find(
        SpecialRelationType type,
        IReadOnlyList<string> ids,
        Binding? excluded,
        Action<string>? log,
        out BondBindingHealth health)
    {
        var metadataSamples = CollectMetadataSamples(type, ids);
        // Spouse positives alone can tie between the real spouse state and a
        // wider state that also contains every spouse. Non-spouse negatives
        // penalize the wider state: it wrongly contains non-spouses,
        // the spouse state must not.
        var negativeSamples = type == SpecialRelationType.SPOUSE
            ? CollectMetadataNegativeSamples(ids)
            : null;
        IReadOnlyList<(HeroRecord Hero, string Partner)>? cachedFallbackSamples = null;
        IReadOnlyList<(HeroRecord Hero, string Partner)> GetFallbackSamples() =>
            cachedFallbackSamples ??= type == SpecialRelationType.SWORN_BOND
                ? CollectSwornFallbackSamples(ids, metadataSamples, excluded)
                : CollectSpouseFallbackSamples(ids, metadataSamples);

        var excludedState = excluded?.State == null ? Array.Empty<PropertyInfo>() : new[] { excluded.State };
        var stateMatch = RuntimeFieldMatcher.DiscoverProperty(
            typeof(BondState),
            StatePropertyTypes,
            metadataSamples,
            static (property, sample) => MatchesState(property, sample.Hero.State(), sample.Partner),
            excludedState,
            GetFallbackSamples,
            negativeSamples: negativeSamples);

        var heroMatch = RuntimeFieldMatcher.DiscoverProperty(
            typeof(HeroRecord),
            typeof(NativeBondList),
            metadataSamples,
            static (property, sample) => MatchesHeroList(property, sample.Hero, sample.Partner),
            excluded?.Hero,
            GetFallbackSamples,
            negativeSamples: negativeSamples);

        var overallMode = stateMatch.Property == null
            ? DiscoveryMode.Unverified
            : stateMatch.Mode;

        health = new BondBindingHealth(
            type.ToString(),
            overallMode,
            stateMatch.Property?.Name,
            stateMatch.Property?.PropertyType.Name,
            heroMatch.Property?.Name,
            Math.Max(metadataSamples.Count, Math.Max(stateMatch.SampleCount, heroMatch.SampleCount)),
            stateMatch.Score,
            heroMatch.Score);

        log?.Invoke($"BondInterop.Discover({type}): mode={RuntimeFieldMatcher.FormatMode(overallMode)}, " +
            $"metaSamples={metadataSamples.Count}, negSamples={negativeSamples?.Count ?? 0}, " +
            $"state={stateMatch.Property?.Name ?? "<none>"} ({stateMatch.Property?.PropertyType.Name ?? "-"}, " +
            $"{RuntimeFieldMatcher.FormatMode(stateMatch.Mode)}, score={stateMatch.Score}/{stateMatch.SampleCount}) [{stateMatch.Diagnostics}], " +
            $"hero={heroMatch.Property?.Name ?? "<none>"} ({RuntimeFieldMatcher.FormatMode(heroMatch.Mode)}, " +
            $"score={heroMatch.Score}/{heroMatch.SampleCount}) [{heroMatch.Diagnostics}]");

        return new Binding(stateMatch.Property, heroMatch.Property, stateMatch.SecondaryProperty);
    }

    private PropertyInfo? FindRelationLevels(
        IReadOnlyList<string> ids,
        Binding? swornBinding,
        Binding? spouseBinding,
        Action<string>? log,
        out BondBindingHealth health)
    {
        var excluded = new[] { swornBinding?.State, spouseBinding?.State }
            .Where(static p => p != null)
            .Cast<PropertyInfo>()
            .ToArray();
        var metadataSamples = CollectRelationLevelMetadataSamples(ids);
        IReadOnlyList<(HeroRecord Hero, string Partner, int Code)>? cachedFallbackSamples = null;
        IReadOnlyList<(HeroRecord Hero, string Partner, int Code)> GetFallbackSamples() =>
            cachedFallbackSamples ??= CollectRelationLevelFallbackSamples(ids, metadataSamples, excluded);

        var match = RuntimeFieldMatcher.DiscoverProperty(
            typeof(BondState),
            new[] { typeof(NativeDict) },
            metadataSamples,
            static (property, sample) => MatchesRelationLevel(property, sample.Hero.State(), sample.Partner, sample.Code),
            excluded,
            GetFallbackSamples);

        health = new BondBindingHealth(
            "RELATION_LEVEL",
            match.Mode,
            match.Property?.Name,
            match.Property?.PropertyType.Name,
            null,
            Math.Max(metadataSamples.Count, match.SampleCount),
            match.Score,
            0);

        log?.Invoke($"BondInterop.Discover(RELATION_LEVEL): mode={RuntimeFieldMatcher.FormatMode(match.Mode)}, " +
            $"metaSamples={metadataSamples.Count}, " +
            $"state={match.Property?.Name ?? "<none>"} ({match.Property?.PropertyType.Name ?? "-"}, " +
            $"{RuntimeFieldMatcher.FormatMode(match.Mode)}, score={match.Score}/{match.SampleCount}) [{match.Diagnostics}]");

        return match.Property;
    }

    private List<(HeroRecord Hero, string Partner, int Code)> CollectRelationLevelMetadataSamples(IReadOnlyList<string> ids)
    {
        var negativeSamples = new List<(HeroRecord Hero, string Partner, int Code)>();
        var positiveSamples = new List<(HeroRecord Hero, string Partner, int Code)>();
        foreach (var id in ids)
        {
            if (!metadata.Heroes.TryGetValue(id, out var hero) || hero.HistoricalAffinity.Count == 0)
                continue;
            var gameHero = WorldInterop.FindHero(id);
            if (gameHero?.State() == null)
                continue;
            foreach (var (partner, code) in hero.HistoricalAffinity)
            {
                if (string.IsNullOrWhiteSpace(partner) || code == 4)
                    continue;
                if (code <= 3 && negativeSamples.Count < MaxSamples)
                    negativeSamples.Add((gameHero, partner, code));
                else if (code >= 5 && positiveSamples.Count < MaxSamples)
                    positiveSamples.Add((gameHero, partner, code));
                if (negativeSamples.Count + positiveSamples.Count >= MaxSamples * 2)
                    break;
            }
        }
        var combined = new List<(HeroRecord Hero, string Partner, int Code)>(MaxSamples);
        var half = MaxSamples / 2;
        var negativeTake = Math.Min(negativeSamples.Count, Math.Max(half, MaxSamples - positiveSamples.Count));
        for (var i = 0; i < negativeTake; i++)
            combined.Add(negativeSamples[i]);
        for (var i = 0; i < positiveSamples.Count && combined.Count < MaxSamples; i++)
            combined.Add(positiveSamples[i]);
        return combined;
    }

    private static List<(HeroRecord Hero, string Partner, int Code)> CollectRelationLevelFallbackSamples(
        IReadOnlyList<string> ids,
        IReadOnlyList<(HeroRecord Hero, string Partner, int Code)> metadataSamples,
        PropertyInfo[] excluded)
    {
        var samples = new List<(HeroRecord Hero, string Partner, int Code)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var sample in metadataSamples)
        {
            var heroId = sample.Hero.NativeId();
            if (!string.IsNullOrWhiteSpace(heroId) && !string.IsNullOrWhiteSpace(sample.Partner) &&
                seen.Add((heroId, sample.Partner)))
            {
                samples.Add(sample);
            }
            if (samples.Count >= MaxSamples)
                return samples;
        }

        var dictCandidates = RuntimeFieldMatcher.CandidateProperties(typeof(BondState), new[] { typeof(NativeDict) }, excluded);
        foreach (var id in ids)
        {
            if (samples.Count >= MaxSamples)
                break;
            var hero = WorldInterop.FindHero(id);
            if (hero?.State() == null)
                continue;

            var partnerIds = CollectCandidatePartnerIds(hero, dictCandidates, Array.Empty<PropertyInfo>());
            foreach (var partnerId in partnerIds)
            {
                if (partnerId == id)
                    continue;
                if (hero.RepresentativeScore(partnerId) < 0 || hero.IsHostileTo(partnerId))
                {
                    if (seen.Add((id, partnerId)))
                        samples.Add((hero, partnerId, 1));
                    if (samples.Count >= MaxSamples)
                        break;
                }
            }
        }
        return samples;
    }

    private static bool MatchesRelationLevel(PropertyInfo property, BondState? state, string partnerId, int code)
    {
        if (state == null ||
            !RuntimeFieldMatcher.TryGetValue<NativeDict>(property, state, out var dict) ||
            dict == null ||
            !dict.TryGetValue(partnerId, out var level))
        {
            return false;
        }
        return code <= 3 ? level is >= -3 and < 0 : level is > 0 and <= 5;
    }

    private List<(HeroRecord Hero, string Partner)> CollectMetadataSamples(SpecialRelationType type, IReadOnlyList<string> ids)
    {
        var limit = type == SpecialRelationType.SPOUSE ? SpouseMaxSamples : MaxSamples;
        var samples = new List<(HeroRecord Hero, string Partner)>();
        foreach (var id in ids)
        {
            if (!metadata.Heroes.TryGetValue(id, out var hero))
                continue;
            var gameHero = WorldInterop.FindHero(id);
            if (gameHero?.State() == null)
                continue;
            foreach (var (partner, relation) in hero.Relations)
            {
                if (relation == type)
                    samples.Add((gameHero, partner));
                if (samples.Count >= limit)
                    return samples;
            }
        }
        return samples;
    }

    private List<(HeroRecord Hero, string Partner)> CollectMetadataNegativeSamples(IReadOnlyList<string> ids)
    {
        var samples = new List<(HeroRecord Hero, string Partner)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var id in ids)
        {
            if (!metadata.Heroes.TryGetValue(id, out var hero))
                continue;
            var gameHero = WorldInterop.FindHero(id);
            if (gameHero?.State() == null)
                continue;
            foreach (var (partner, relation) in hero.Relations)
            {
                if (relation == SpecialRelationType.SPOUSE)
                    continue;
                if (string.IsNullOrWhiteSpace(partner) || partner == id)
                    continue;
                if (seen.Add((id, partner)))
                    samples.Add((gameHero, partner));
                if (samples.Count >= SpouseMaxSamples)
                    return samples;
            }
        }
        return samples;
    }

    private static List<(HeroRecord Hero, string Partner)> CollectSwornFallbackSamples(
        IReadOnlyList<string> ids,
        IReadOnlyList<(HeroRecord Hero, string Partner)> metadataSamples,
        Binding? excluded)
    {
        var samples = new List<(HeroRecord Hero, string Partner)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var sample in metadataSamples)
        {
            var heroId = sample.Hero.NativeId();
            if (!string.IsNullOrWhiteSpace(heroId) && !string.IsNullOrWhiteSpace(sample.Partner) &&
                seen.Add((heroId, sample.Partner)))
            {
                samples.Add(sample);
            }
            if (!string.IsNullOrWhiteSpace(heroId) &&
                WorldInterop.FindHero(sample.Partner) is { } partnerHero && partnerHero.State() is not null &&
                IsBrothership(partnerHero, heroId) &&
                seen.Add((sample.Partner, heroId)))
            {
                samples.Add((partnerHero, heroId));
            }
            if (samples.Count >= MaxSamples)
                return samples;
        }

        var excludedState = excluded?.State == null ? Array.Empty<PropertyInfo>() : new[] { excluded.State };
        var excludedHero = excluded?.Hero == null ? Array.Empty<PropertyInfo>() : new[] { excluded.Hero };
        var stateCandidates = RuntimeFieldMatcher.CandidateProperties(typeof(BondState), StatePropertyTypes, excludedState);
        var heroCandidates = RuntimeFieldMatcher.CandidateProperties(typeof(HeroRecord), new[] { typeof(NativeBondList) }, excludedHero);

        foreach (var id in ids)
        {
            if (samples.Count >= MaxSamples)
                break;
            var hero = WorldInterop.FindHero(id);
            if (hero?.State() == null)
                continue;

            var partnerIds = CollectCandidatePartnerIds(hero, stateCandidates, heroCandidates);
            foreach (var partnerId in partnerIds)
            {
                if (partnerId == id || !IsBrothership(hero, partnerId))
                    continue;
                if (seen.Add((id, partnerId)))
                    samples.Add((hero, partnerId));
                if (samples.Count < MaxSamples &&
                    WorldInterop.FindHero(partnerId) is { } partnerHero && partnerHero.State() is not null &&
                    IsBrothership(partnerHero, id) &&
                    seen.Add((partnerId, id)))
                {
                    samples.Add((partnerHero, id));
                }
                if (samples.Count >= MaxSamples)
                    break;
            }
        }
        return samples;
    }

    private static List<(HeroRecord Hero, string Partner)> CollectSpouseFallbackSamples(
        IReadOnlyList<string> ids,
        IReadOnlyList<(HeroRecord Hero, string Partner)> metadataSamples)
    {
        var samples = new List<(HeroRecord Hero, string Partner)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var sample in metadataSamples)
        {
            var heroId = sample.Hero.NativeId();
            if (!string.IsNullOrWhiteSpace(heroId) && !string.IsNullOrWhiteSpace(sample.Partner) &&
                seen.Add((heroId, sample.Partner)))
            {
                samples.Add(sample);
            }
            if (samples.Count >= SpouseMaxSamples)
                return samples;
        }

        var player = WorldInterop.Player;
        if (player is not { HasState: true } || string.IsNullOrWhiteSpace(player.Id))
            return samples;

        foreach (var id in ids)
        {
            if (samples.Count >= SpouseMaxSamples)
                break;
            if (id == player.Id || !HeroInterop.IsNativePlayerSpouse(id))
                continue;
            if (seen.Add((player.Id, id)))
                samples.Add((player.Native, id));
            if (samples.Count < SpouseMaxSamples &&
                WorldInterop.FindHero(id) is { } spouseHero && spouseHero.State() is not null &&
                seen.Add((id, player.Id)))
            {
                samples.Add((spouseHero, player.Id));
            }
        }
        return samples;
    }

    private static HashSet<string> CollectCandidatePartnerIds(
        HeroRecord hero,
        PropertyInfo[] stateCandidates,
        PropertyInfo[] heroCandidates)
    {
        var partners = new HashSet<string>(StringComparer.Ordinal);
        var state = hero.State();
        if (state != null)
        {
            for (var i = 0; i < stateCandidates.Length; i++)
            {
                if (!RuntimeFieldMatcher.TryGetValue<object>(stateCandidates[i], state, out var raw))
                    continue;
                if (raw is NativeList list && list.Count > 0)
                {
                    for (var j = 0; j < list.Count; j++)
                        if (!string.IsNullOrWhiteSpace(list[j]))
                            partners.Add(list[j]);
                }
                else if (raw is NativeDict dict && dict.Count > 0)
                {
                    foreach (var entry in dict)
                        if (!string.IsNullOrWhiteSpace(entry.Key))
                            partners.Add(entry.Key);
                }
            }
        }

        for (var i = 0; i < heroCandidates.Length; i++)
        {
            if (!RuntimeFieldMatcher.TryGetValue<NativeBondList>(heroCandidates[i], hero, out var list) ||
                list == null || list.Count == 0)
                continue;
            for (var j = 0; j < list.Count; j++)
                if (!string.IsNullOrWhiteSpace(list[j]?.PartnerId()))
                    partners.Add(list[j].PartnerId());
        }
        return partners;
    }

    private static bool IsBrothership(HeroRecord hero, string partnerId)
    {
        var value = 0;
        return hero.RelationKind(partnerId, ref value) == NativeRelationKind.Brothership;
    }

    private static bool MatchesState(PropertyInfo property, BondState? state, string partnerId)
    {
        if (state == null || !RuntimeFieldMatcher.TryGetValue<object>(property, state, out var raw))
            return false;
        return raw switch
        {
            NativeList list => list.Contains(partnerId),
            NativeDict dict => dict.ContainsKey(partnerId),
            _ => false,
        };
    }

    private static bool MatchesHeroList(PropertyInfo property, HeroRecord hero, string partnerId) =>
        RuntimeFieldMatcher.TryGetValue<NativeBondList>(property, hero, out var list) &&
        list != null &&
        Contains(list, partnerId);

    public NativeSocialSnapshot? CaptureSocial(
        HeroRecord hero,
        HeroMetadata? baseline,
        string playerId,
        IReadOnlyList<string>? traits)
    {
        var ownerId = hero.NativeId();
        var outgoingLevels = CaptureOutgoingLevels(hero, ownerId);
        var liveFamily = FamilyReader.Read(ownerId, hero.FatherId, hero.MotherId, hero.ChildIds, hero.SiblingIds);
        var scenarioFamily = baseline?.ScenarioFamily;
        var specialRelations = CaptureSpecialRelations(hero, baseline, ownerId, playerId);
        var mutableBonds = CaptureMutableBonds(hero, ownerId, playerId);
        diagnostics.ObserveStorage(hero, ownerId, specialRelations);
        diagnostics.ObserveProfile(hero, ownerId, playerId, traits);
        var playerRelationship = CapturePlayerRelationship(hero, ownerId, playerId, specialRelations);

        if (playerRelationship == null && outgoingLevels == null && specialRelations == null &&
            scenarioFamily == null && liveFamily == null && mutableBonds == null)
            return null;

        return new NativeSocialSnapshot(
            PlayerRelationship: playerRelationship,
            OutgoingLevels: outgoingLevels,
            SpecialRelations: specialRelations,
            ScenarioFamily: scenarioFamily,
            LiveFamily: liveFamily,
            MutableBonds: mutableBonds);
    }

    // Independent mutable-bond observations so blood roles in specialRelations never hide
    // a concurrent SWORN_BOND, BELOVED, LOVER, or SPOUSE bond (#68, R4).
    private IReadOnlyDictionary<string, IReadOnlyList<BondType>>? CaptureMutableBonds(
        HeroRecord hero,
        string ownerId,
        string playerId)
    {
        var swornIds = CaptureDictIds(() => hero.State()?.SwornBonds());
        var romanticIds = CaptureDictIds(() => hero.State()?.SpouseBonds());
        var spouseIds = CaptureSpouseIds(hero);
        if (swornIds == null || romanticIds == null || spouseIds == null)
            return null;
        var belovedIds = CaptureBelovedPartners(hero, ownerId, playerId, romanticIds, spouseIds);

        var partners = new SortedSet<string>(StringComparer.Ordinal);
        partners.UnionWith(swornIds);
        partners.UnionWith(romanticIds);
        partners.UnionWith(spouseIds);
        partners.Remove(ownerId);

        var result = new SortedDictionary<string, IReadOnlyList<BondType>>(StringComparer.Ordinal);
        foreach (var partner in partners)
        {
            if (string.IsNullOrWhiteSpace(partner))
                continue;
            var held = new List<BondType>(2);
            if (swornIds.Contains(partner))
                held.Add(BondType.SWORN_BOND);
            if (spouseIds.Contains(partner))
                held.Add(BondType.SPOUSE);
            else if (romanticIds.Contains(partner))
                held.Add(belovedIds?.Contains(partner) == true ? BondType.BELOVED : BondType.LOVER);
            if (held.Count > 0)
                result[partner] = held.ToArray();
        }
        return result;
    }

    // Family, sworn, romance and spouse sources collapse to one role per
    // directed partner. If any input is unavailable or a conflict stays
    // unresolved, the owner's whole map is omitted for this tick (the
    // previous confirmed map stands server-side) and the conflict is logged;
    // the other observations above are still sent.
    private IReadOnlyDictionary<string, SpecialRelationType>? CaptureSpecialRelations(
        HeroRecord hero,
        HeroMetadata? baseline,
        string ownerId,
        string playerId)
    {
        var romanticBonds = CaptureDictIds(() => hero.State()?.SpouseBonds());
        var spouses = CaptureSpouseIds(hero);
        var belovedPartners = CaptureBelovedPartners(hero, ownerId, playerId, romanticBonds, spouses);
        var inputs = new SpecialRelationsNormalizer.Inputs(
            ownerId,
            baseline?.FamilyRoles,
            CaptureDictIds(() => hero.State()?.SwornBonds()),
            romanticBonds,
            spouses,
            belovedPartners);
        if (SpecialRelationsNormalizer.TryNormalize(inputs, out var resolved, out var issues))
            return resolved;
        foreach (var diagnostic in issues)
            diagnostics.Warn(
                "BondInterop.CaptureSocial specialRelations omitted: " + diagnostic + ".");
        return null;
    }

    private static IReadOnlySet<string>? CaptureBelovedPartners(
        HeroRecord hero,
        string ownerId,
        string playerId,
        IReadOnlySet<string>? romanticBonds,
        IReadOnlySet<string>? spouses)
    {
        if (romanticBonds == null || romanticBonds.Count == 0)
            return null;
        HashSet<string>? beloved = null;
        if (ownerId != playerId)
        {
            if (romanticBonds.Contains(playerId) &&
                spouses?.Contains(playerId) != true &&
                IsGirlfriendStage(hero))
            {
                beloved = new HashSet<string>(StringComparer.Ordinal) { playerId };
            }
            return beloved;
        }

        foreach (var partnerId in romanticBonds)
        {
            if (partnerId == ownerId || spouses?.Contains(partnerId) == true)
                continue;
            var partner = WorldInterop.FindHero(partnerId);
            if (partner != null && IsGirlfriendStage(partner))
                (beloved ??= new HashSet<string>(StringComparer.Ordinal)).Add(partnerId);
        }
        return beloved;
    }

    private static bool IsGirlfriendStage(HeroRecord npc)
    {
        try
        {
            return NativeRelationCodes.MapStage(npc.RelationStageCode()).Stage == RelationStage.GIRLFRIEND;
        }
        catch
        {
            return false;
        }
    }

    // The player observation is atomic: stage, displayed level, the four
    // counters and the representative score are all read inside this block
    // or the observation is omitted entirely. The localized display text is
    // read best-effort for diagnostics only.
    private NativePlayerRelationship? CapturePlayerRelationship(
        HeroRecord hero,
        string ownerId,
        string playerId,
        IReadOnlyDictionary<string, SpecialRelationType>? specialRelations)
    {
        if (ownerId == playerId)
            return null;
        try
        {
            var read = HeroInterop.Read(hero, playerId);
            var stageCode = hero.RelationStageCode();
            var representativeScore = hero.RepresentativeScore(playerId);
            var levelCode = hero.PlayerRelationLevel();
            var stage = NativeRelationCodes.MapStage(stageCode);
            var level = NativeRelationCodes.MapPlayerLevel(stageCode, levelCode);
            var displayedType = TryReadDisplayedType(hero);
            diagnostics.ObservePlayer(hero, ownerId, playerId, displayedType, stage.Stage != null,
                specialRelations);
            var metrics = new NativePlayerMetrics(read.Favor, read.Respect, read.Gratitude, read.Approval);
            return new NativePlayerRelationship(stage, level, metrics, representativeScore);
        }
        catch (Exception ex)
        {
            diagnostics.PlayerReadFailed(ownerId, playerId, ex);
            diagnostics.Warn(
                $"BondInterop.CaptureSocial playerRelationship unavailable for {ownerId}: " +
                $"{ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private static string? TryReadDisplayedType(HeroRecord hero)
    {
        try { return hero.DisplayedRelationType(); }
        catch { return null; }
    }

    private static IReadOnlyDictionary<string, NativeRelationLevel>? CaptureOutgoingLevels(
        HeroRecord hero, string ownerId)
    {
        try
        {
            var levels = hero.State()?.RelationLevels();
            if (levels == null)
                return null;
            var outgoing = new Dictionary<string, NativeRelationLevel>(StringComparer.Ordinal);
            foreach (var entry in levels)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || entry.Key == ownerId)
                    continue;
                outgoing[entry.Key] = NativeRelationCodes.MapLevel(entry.Value);
            }
            return outgoing;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static IReadOnlySet<string>? CaptureDictIds(Func<NativeDict?> read)
    {
        try
        {
            var dict = read();
            if (dict == null)
                return null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in dict)
                if (!string.IsNullOrWhiteSpace(entry.Key))
                    ids.Add(entry.Key);
            return ids;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static IReadOnlySet<string>? CaptureSpouseIds(HeroRecord hero)
    {
        try
        {
            var list = hero.State()?.SpouseList();
            if (list == null)
                return null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
                if (!string.IsNullOrWhiteSpace(list[i]))
                    ids.Add(list[i]);
            return ids;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public bool Apply(HeroRecord first, HeroRecord second, BondType type, Action<string>? log = null)
    {
        var binding = type is BondType.SPOUSE or BondType.BELOVED or BondType.LOVER ? spouses : sworn;
        var rawA = binding?.State?.GetValue(first.State());
        var rawB = binding?.State?.GetValue(second.State());
        var heroA = binding?.Hero?.GetValue(first) as NativeBondList;
        var heroB = binding?.Hero?.GetValue(second) as NativeBondList;

        var firstFavor = Math.Max(100, first.Favor(second.NativeId()));
        var secondFavor = Math.Max(100, second.Favor(first.NativeId()));
        var isSwornBond = type == BondType.SWORN_BOND;
        var favorA = isSwornBond ? Math.Max(firstFavor, secondFavor) : firstFavor;
        var favorB = isSwornBond ? Math.Max(firstFavor, secondFavor) : secondFavor;

        var applied = WriteState(rawA, second.NativeId(), favorA) && WriteState(rawB, first.NativeId(), favorB);
        if (!applied)
        {
            log?.Invoke($"BondInterop.Apply({type}) failed: stateProp={binding?.State?.Name ?? "<none>"}, " +
                $"heroProp={binding?.Hero?.Name ?? "<none>"}, " +
                $"rawA={rawA?.GetType().Name ?? "null"} ({first.NativeId()}), " +
                $"rawB={rawB?.GetType().Name ?? "null"} ({second.NativeId()})");
            return false;
        }

        AddHero(heroA, second.NativeId());
        AddHero(heroB, first.NativeId());

        // Spouse discovery may accept a tied secondary structure (the
        // mirror list/dict pair). The native engine may maintain and read
        // both, so mirror the write there best-effort. BELOVED/LOVER intentionally
        // skip the mirror: the dictionary entry alone derives the native
        // romantic kind, the list entry is what promotes it to Spouse.
        if (type == BondType.SPOUSE && binding?.SecondaryState is { } secondary)
        {
            WriteState(secondary.GetValue(first.State()), second.NativeId(), favorA);
            WriteState(secondary.GetValue(second.State()), first.NativeId(), favorB);
        }

        return true;
    }

    private static bool WriteState(object? raw, string partnerId, int favor)
    {
        switch (raw)
        {
            case NativeList list:
                AddState(list, partnerId);
                return list.Contains(partnerId);
            case NativeDict dict:
                AddDict(dict, partnerId, favor);
                return dict.ContainsKey(partnerId);
            default:
                return false;
        }
    }

    public bool NormalizeNpcSworn(HeroRecord first, HeroRecord second, Action<string>? log = null)
    {
        var firstBonds = first.State()?.SwornBonds();
        var secondBonds = second.State()?.SwornBonds();
        if (firstBonds == null || secondBonds == null ||
            !firstBonds.TryGetValue(second.NativeId(), out var firstValue) ||
            !secondBonds.TryGetValue(first.NativeId(), out var secondValue))
        {
            log?.Invoke($"BondInterop.NormalizeNpcSworn failed: bond missing {first.NativeId()}<->{second.NativeId()}.");
            return false;
        }

        var bonded = Math.Max(firstValue, secondValue);
        firstBonds[second.NativeId()] = bonded;
        secondBonds[first.NativeId()] = bonded;
        // Keep the existing NPC panel workaround until a separate tier test.
        try
        {
            SetSwornTier(first);
            SetSwornTier(second);
        }
        catch
        {
            // Diagnostic-grade best effort: the bond dicts above are the
            // authoritative write; tier tables only affect panel labels.
        }
        // Clean duplicate rows only on explicit NPC settlement or load sweep.
        first.State()?.RelationLevels()?.Remove(second.NativeId());
        second.State()?.RelationLevels()?.Remove(first.NativeId());
        log?.Invoke($"BondInterop.NormalizeNpcSworn {first.NativeId()}<->{second.NativeId()}: " +
            $"bond {firstValue}/{secondValue}->{bonded}/{bonded}, " +
            $"level {LevelOf(first, second.NativeId())}/{LevelOf(second, first.NativeId())}, " +
            $"favor {first.Favor(second.NativeId())}/{second.Favor(first.NativeId())}.");
        SwornBondSaveInterop.TrackPair(first.NativeId(), second.NativeId());
        return true;
    }

    public BondRepairResult RevokeWithVerification(
        string commandId,
        string firstId,
        string secondId,
        string? playerId,
        BondType relation,
        RelationLevel? restoredLevelAToB,
        RelationLevel? restoredLevelBToA,
        Action<string>? log = null)
    {
        var pair = string.CompareOrdinal(firstId, secondId) <= 0
            ? new HeroPair(firstId, secondId)
            : new HeroPair(secondId, firstId);
        var first = WorldInterop.FindHero(pair.HeroA);
        var second = WorldInterop.FindHero(pair.HeroB);
        if (first?.State() == null || second?.State() == null)
            return new BondRepairResult(commandId, pair, BondRepairStatus.INCOMPLETE, Reason: "hero_unavailable");

        var rolesA = CaptureMutableBonds(first, pair.HeroA, playerId ?? "");
        var rolesB = CaptureMutableBonds(second, pair.HeroB, playerId ?? "");
        if (rolesA == null || rolesB == null)
            return new BondRepairResult(commandId, pair, BondRepairStatus.INCOMPLETE, Reason: "role_check_unavailable");
        var current = (rolesA.GetValueOrDefault(pair.HeroB) ?? Array.Empty<BondType>())
            .Union(rolesB.GetValueOrDefault(pair.HeroA) ?? Array.Empty<BondType>()).ToArray();
        if (BondRepairVerifier.CheckRoles(relation, current, restoredLevelAToB != null || restoredLevelBToA != null) is { } stop)
            return new BondRepairResult(commandId, pair, stop, Reason: "protected_or_changed_role");

        bool? HasBond(HeroRecord owner, string partnerId)
        {
            try
            {
                if (relation == BondType.SWORN_BOND)
                {
                    var dict = owner.State()?.SwornBonds();
                    var list = sworn?.Hero?.GetValue(owner) as NativeBondList;
                    if (dict == null) return null;
                    return dict.ContainsKey(partnerId) || (list != null && Contains(list, partnerId));
                }
                else
                {
                    var dict = owner.State()?.SpouseBonds();
                    var list = spouses?.Hero?.GetValue(owner) as NativeBondList;
                    if (dict == null) return null;
                    return dict.ContainsKey(partnerId) || (list != null && Contains(list, partnerId));
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        bool RemoveBond(HeroRecord owner, string partnerId)
        {
            try
            {
                if (relation == BondType.SWORN_BOND)
                {
                    owner.State()?.SwornBonds()?.Remove(partnerId);
                    RemoveHero(sworn?.Hero?.GetValue(owner) as NativeBondList, partnerId);
                }
                else
                {
                    owner.State()?.SpouseBonds()?.Remove(partnerId);
                    RemoveHero(spouses?.Hero?.GetValue(owner) as NativeBondList, partnerId);
                }
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke($"BondInterop.RevokeWithVerification remove failed {owner.NativeId()}->{partnerId}: {ex.Message}");
                return false;
            }
        }

        bool WriteLevel(HeroRecord owner, string partnerId, int code)
        {
            try
            {
                if (owner.State()?.RelationLevels() is not { } dict)
                    return false;
                dict[partnerId] = code;
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke($"BondInterop.RevokeWithVerification level write failed {owner.NativeId()}->{partnerId}: {ex.Message}");
                return false;
            }
        }

        int? ReadLevel(HeroRecord owner, string partnerId)
        {
            try { return owner.State()?.RelationLevels()?.TryGetValue(partnerId, out var code) == true ? code : null; }
            catch (Exception) { return null; }
        }

        bool? IsSpouseBoth()
        {
            try
            {
                if (first.State()?.SpouseList() == null || second.State()?.SpouseList() == null)
                    return null;
                return AreSpouses(first, second) ||
                    first.State()?.SpouseList()?.Contains(pair.HeroB) == true ||
                    second.State()?.SpouseList()?.Contains(pair.HeroA) == true;
            }
            catch (Exception)
            {
                return null;
            }
        }

        bool? HasSharedChild()
        {
            try
            {
                var cA = first.ChildIds();
                var cB = second.ChildIds();
                if (cA == null || cB == null)
                    return null;
                var setA = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in cA)
                {
                    if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                        return null;
                    setA.Add(id);
                }
                var setB = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in cB)
                {
                    if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                        return null;
                    if (setA.Contains(id))
                        return true;
                    setB.Add(id);
                }
                // Include deceased, generated and off-roster records, not just visible heroes.
                var roster = WorldInterop.RosterIds().Select(id =>
                {
                    var child = WorldInterop.FindHero(id) ?? throw new InvalidOperationException("Incomplete roster");
                    return (id, child.FatherId(), child.MotherId());
                });
                return BondRepairVerifier.SharedChild(pair, setA, setB, roster);
            }
            catch (Exception)
            {
                return null;
            }
        }

        string SnapshotProtectedRoles(HeroRecord owner)
        {
            static string JoinSet(IEnumerable<string>? values)
            {
                if (values == null) return "<null>";
                var sorted = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var v in values)
                    if (!string.IsNullOrWhiteSpace(v))
                        sorted.Add(v);
                return string.Join(",", sorted);
            }
            static string JoinSpouses(HeroRecord h)
            {
                var list = h.State()?.SpouseList();
                if (list == null) return "<null>";
                var sorted = new SortedSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < list.Count; i++)
                    if (!string.IsNullOrWhiteSpace(list[i]))
                        sorted.Add(list[i]);
                return string.Join(",", sorted);
            }
            var protectedRomance = relation == BondType.SWORN_BOND
                ? owner.State()?.SpouseBonds()?.ContainsKey(owner.NativeId() == pair.HeroA ? pair.HeroB : pair.HeroA)
                : null;
            return $"{protectedRomance}|{owner.FatherId() ?? "<null>"}|{owner.MotherId() ?? "<null>"}|{JoinSet(owner.ChildIds())}|{JoinSet(owner.SiblingIds())}|{JoinSpouses(owner)}";
        }

        string? beforeProtectedA = null;
        string? beforeProtectedB = null;
        try
        {
            beforeProtectedA = SnapshotProtectedRoles(first);
            beforeProtectedB = SnapshotProtectedRoles(second);
        }
        catch (Exception)
        {
            return new BondRepairResult(commandId, pair, BondRepairStatus.INCOMPLETE, Reason: "protected_role_snapshot_failed");
        }

        bool CheckProtectedRolesIntact()
        {
            try
            {
                return beforeProtectedA == SnapshotProtectedRoles(first) &&
                    beforeProtectedB == SnapshotProtectedRoles(second);
            }
            catch (Exception)
            {
                return false;
            }
        }

        if (!repairProgress.TryGetValue(commandId, out var progress))
            repairProgress[commandId] = progress = new BondRepairVerifier.Progress();
        var result = BondRepairVerifier.Execute(
            commandId: commandId,
            pair: pair,
            playerId: playerId,
            relation: relation,
            restoredLevelAToB: restoredLevelAToB,
            restoredLevelBToA: restoredLevelBToA,
            mapLevelCode: lvl => NativeRelationCodes.TryToFriendshipCode(lvl, out var code) ? code : null,
            ops: new BondRepairVerifier.Operations(
                IsActiveSpouse: IsSpouseBoth,
                IsProtectedChildState: HasSharedChild,
                HasBondFirstToSecond: () => HasBond(first, pair.HeroB),
                HasBondSecondToFirst: () => HasBond(second, pair.HeroA),
                RemoveFirstToSecond: () => RemoveBond(first, pair.HeroB),
                RemoveSecondToFirst: () => RemoveBond(second, pair.HeroA),
                WriteLevelFirstToSecond: code => WriteLevel(first, pair.HeroB, code),
                WriteLevelSecondToFirst: code => WriteLevel(second, pair.HeroA, code),
                ReadLevelFirstToSecond: () => ReadLevel(first, pair.HeroB),
                ReadLevelSecondToFirst: () => ReadLevel(second, pair.HeroA),
                ProtectedRolesIntact: CheckProtectedRolesIntact),
            progress: progress);
        log?.Invoke($"BondInterop.RevokeWithVerification {commandId} {pair.HeroA}<->{pair.HeroB} ({relation}): status={result.Status}, reason={result.Reason ?? "ok"}.");
        return result;
    }

    // Priority Spouse > Lover > Sworn: a stale sworn entry must not survive
    // a spouse/lover bond between the same pair (the panel then lists the
    // partner twice, once per bond). Removal is best-effort per direction.
    public void ClearSworn(HeroRecord first, HeroRecord second, Action<string>? log = null)
    {
        var firstId = first.NativeId();
        var secondId = second.NativeId();
        var removed = false;
        try { removed |= first.State()?.SwornBonds()?.Remove(secondId) == true; }
        catch (Exception) { }
        try { removed |= second.State()?.SwornBonds()?.Remove(firstId) == true; }
        catch (Exception) { }
        try { removed |= RemoveHero(sworn?.Hero?.GetValue(first) as NativeBondList, secondId); }
        catch (Exception) { }
        try { removed |= RemoveHero(sworn?.Hero?.GetValue(second) as NativeBondList, firstId); }
        catch (Exception) { }
        if (removed)
            log?.Invoke($"BondInterop.ClearSworn {firstId}<->{secondId}: removed stale sworn entries.");
    }

    // Revokes an invalid non-spouse romantic bond (BELOVED / LOVER) while strictly preserving
    // any confirmed SPOUSE entry (SpouseList / AreSpouses).
    public void ClearNonSpouseRomance(HeroRecord first, HeroRecord second, Action<string>? log = null)
    {
        var firstId = first.NativeId();
        var secondId = second.NativeId();
        if (AreSpouses(first, second) ||
            first.State()?.SpouseList()?.Contains(secondId) == true ||
            second.State()?.SpouseList()?.Contains(firstId) == true)
        {
            log?.Invoke($"BondInterop.ClearNonSpouseRomance skipped {firstId}<->{secondId}: active spouse preserved.");
            return;
        }
        var removed = false;
        try { removed |= first.State()?.SpouseBonds()?.Remove(secondId) == true; }
        catch (Exception) { }
        try { removed |= second.State()?.SpouseBonds()?.Remove(firstId) == true; }
        catch (Exception) { }
        try { removed |= RemoveHero(spouses?.Hero?.GetValue(first) as NativeBondList, secondId); }
        catch (Exception) { }
        try { removed |= RemoveHero(spouses?.Hero?.GetValue(second) as NativeBondList, firstId); }
        catch (Exception) { }
        if (removed)
            log?.Invoke($"BondInterop.ClearNonSpouseRomance {firstId}<->{secondId}: removed invalid romantic entries.");
    }

    // Restores positive directional friendship tiers in CDGIJNJECOF after revoking an extended/curated
    // kinship bond so the pair displays Friend/Good Friend/Best Friend instead of unacquainted.
    public void SetRelationLevels(
        HeroRecord first,
        HeroRecord second,
        RelationLevel? levelFirstToSecond,
        RelationLevel? levelSecondToFirst,
        Action<string>? log = null)
    {
        var firstId = first.NativeId();
        var secondId = second.NativeId();
        var updated = false;
        if (levelFirstToSecond is { } a && NativeRelationCodes.TryToFriendshipCode(a, out var codeA))
        {
            try
            {
                if (first.State()?.RelationLevels() is { } dictA)
                {
                    dictA[secondId] = codeA;
                    updated = true;
                }
            }
            catch (Exception) { }
        }
        if (levelSecondToFirst is { } b && NativeRelationCodes.TryToFriendshipCode(b, out var codeB))
        {
            try
            {
                if (second.State()?.RelationLevels() is { } dictB)
                {
                    dictB[firstId] = codeB;
                    updated = true;
                }
            }
            catch (Exception) { }
        }
        if (updated)
            log?.Invoke($"BondInterop.SetRelationLevels {firstId}<->{secondId}: restored {levelFirstToSecond}/{levelSecondToFirst}.");
    }

    private static bool RemoveHero(NativeBondList? list, string id)
    {
        if (list == null)
            return false;
        var removed = false;
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (list[i]?.PartnerId() == id)
            {
                list.RemoveAt(i);
                removed = true;
            }
        }
        return removed;
    }

    // Remove duplicate friendship-tier rows (CDGIJNJECOF) when an NPC<->NPC
    // romantic bond is applied so the Connections panel does not render both
    // a Lover/Spouse card and a stale Friend/Good Friend card for the same pair.
    public void ClearRelationLevels(HeroRecord first, HeroRecord second, Action<string>? log = null)
    {
        var removed = false;
        try { removed |= first.State()?.RelationLevels()?.Remove(second.NativeId()) == true; }
        catch (Exception) { }
        try { removed |= second.State()?.RelationLevels()?.Remove(first.NativeId()) == true; }
        catch (Exception) { }
        if (removed)
            log?.Invoke($"BondInterop.ClearRelationLevels {first.NativeId()}<->{second.NativeId()}: removed duplicate level entries.");
    }

    private static void SetSwornTier(HeroRecord hero)
    {
        var state = hero.State();
        if (state == null)
            return;
        var definitions = state.RelationTierDefinitions();
        if (definitions != null && definitions.Length > 1)
            definitions[1] = 6;
        var scores = state.RelationTierScores();
        if (scores != null && scores.Length > 1 && scores[1] < 8000)
            scores[1] = 8000;
    }

    private static int? LevelOf(HeroRecord hero, string otherId) =>
        hero.State()?.RelationLevels()?.TryGetValue(otherId, out var level) == true ? level : null;

    public bool HasAnySpouse(HeroRecord hero)
    {
        var raw = spouses?.State?.GetValue(hero.State());
        if (raw is NativeList list && list.Count > 0)
            return true;
        if (raw is NativeDict dict && dict.Count > 0)
            return true;
        return spouses?.Hero?.GetValue(hero) is NativeBondList entries && entries.Count > 0;
    }

    public bool AreSpouses(HeroRecord first, HeroRecord second) =>
        ReadSpouseOrLover(first, second.NativeId()) == SpecialRelationType.SPOUSE ||
        ReadSpouseOrLover(second, first.NativeId()) == SpecialRelationType.SPOUSE;

    public bool AreLovers(HeroRecord first, HeroRecord second) =>
        ReadSpouseOrLover(first, second.NativeId()) == SpecialRelationType.LOVER ||
        ReadSpouseOrLover(second, first.NativeId()) == SpecialRelationType.LOVER;

    private SpecialRelationType? ReadSpouseOrLover(HeroRecord hero, string partnerId)
    {
        if (spouses == null)
            return null;
        var inPrimary = spouses.State != null && MatchesState(spouses.State, hero.State(), partnerId);
        var inSecondary = spouses.SecondaryState != null && MatchesState(spouses.SecondaryState, hero.State(), partnerId);
        if (inSecondary)
            return SpecialRelationType.SPOUSE;
        if (inPrimary)
            return spouses.SecondaryState == null ? SpecialRelationType.SPOUSE : SpecialRelationType.LOVER;
        if (spouses.Hero?.GetValue(hero) is NativeBondList entries && Contains(entries, partnerId))
            return SpecialRelationType.SPOUSE;
        return null;
    }

    private static void AddState(NativeList list, string id)
    {
        if (!list.Contains(id))
            list.Add(id);
    }

    private static void AddDict(NativeDict dict, string id, int initialValue)
    {
        if (!dict.ContainsKey(id))
            dict.Add(id, initialValue);
    }

    private static void AddHero(NativeBondList? list, string id)
    {
        if (list != null && !Contains(list, id))
            list.Add(CreateBondEntry(id, 1000));
    }

    private static bool Contains(NativeBondList list, string id)
    {
        for (var i = 0; i < list.Count; i++)
            if (list[i]?.PartnerId() == id)
                return true;
        return false;
    }
}
