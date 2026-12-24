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
    private Action<string>? diagnosticLog;
    private Binding? sworn;
    private Binding? spouses;
    private PropertyInfo? relationLevels;

    private sealed record Binding(PropertyInfo? State, PropertyInfo? Hero, PropertyInfo? SecondaryState = null);

    public BondBindingHealth? SwornHealth { get; private set; }
    public BondBindingHealth? SpouseHealth { get; private set; }
    public BondBindingHealth? RelationLevelHealth { get; private set; }

    public BondInterop(GameMetadata metadata) => this.metadata = metadata;

    public void Discover(IReadOnlyList<string> heroIds, Action<string>? log = null)
    {
        diagnosticLog = log;
        sworn = Find(HeroRelationType.SWORN_BOND, heroIds, null, log, out var swornHealth);
        SwornHealth = swornHealth;
        spouses = Find(HeroRelationType.SPOUSE, heroIds, sworn, log, out var spouseHealth);
        SpouseHealth = spouseHealth;
        relationLevels = FindRelationLevels(heroIds, sworn, spouses, log, out var levelHealth);
        RelationLevelHealth = levelHealth;
    }

    private Binding Find(
        HeroRelationType type,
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
        var negativeSamples = type == HeroRelationType.SPOUSE
            ? CollectMetadataNegativeSamples(ids)
            : null;
        IReadOnlyList<(HeroRecord Hero, string Partner)>? cachedFallbackSamples = null;
        IReadOnlyList<(HeroRecord Hero, string Partner)> GetFallbackSamples() =>
            cachedFallbackSamples ??= type == HeroRelationType.SWORN_BOND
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
            type,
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
            HeroRelationType.HOSTILE,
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

    private List<(HeroRecord Hero, string Partner)> CollectMetadataSamples(HeroRelationType type, IReadOnlyList<string> ids)
    {
        var limit = type == HeroRelationType.SPOUSE ? SpouseMaxSamples : MaxSamples;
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
                if (relation == HeroRelationType.SPOUSE)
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

    public Dictionary<string, HeroRelationType> Read(HeroRecord hero, HeroMetadata? baseline)
    {
        var relations = baseline == null
            ? new Dictionary<string, HeroRelationType>(StringComparer.Ordinal)
            : new Dictionary<string, HeroRelationType>(baseline.Relations, StringComparer.Ordinal);
        Add(sworn, HeroRelationType.SWORN_BOND);
        AddSpouses();
        AddHostileLevels();
        relations.Remove(hero.NativeId());
        return relations;

        void Add(Binding? binding, HeroRelationType type)
        {
            var rawState = binding?.State?.GetValue(hero.State());
            if (rawState is NativeList state)
            {
                for (var i = 0; i < state.Count; i++)
                    if (!string.IsNullOrWhiteSpace(state[i]))
                        relations[state[i]] = type;
            }
            else if (rawState is NativeDict dict)
            {
                foreach (var entry in dict)
                    if (!string.IsNullOrWhiteSpace(entry.Key))
                        relations[entry.Key] = type;
            }
            if (binding?.Hero?.GetValue(hero) is NativeBondList entries)
                for (var i = 0; i < entries.Count; i++)
                    if (!string.IsNullOrWhiteSpace(entries[i]?.PartnerId()))
                        relations[entries[i].PartnerId()] = type;
        }

        // Native derivation: dictionary entry alone reads as Lover, the
        // mirrored list entry promotes it to Spouse (see Apply). Pairs in
        // the secondary list but not the primary dict keep Spouse.
        void AddSpouses()
        {
            if (spouses == null)
                return;
            var primaryIds = StateIds(spouses.State);
            var secondaryIds = StateIds(spouses.SecondaryState);
            if (primaryIds != null)
            {
                foreach (var id in primaryIds)
                    relations[id] = secondaryIds == null || secondaryIds.Contains(id)
                        ? HeroRelationType.SPOUSE
                        : HeroRelationType.LOVER;
            }
            if (secondaryIds != null)
            {
                foreach (var id in secondaryIds)
                    relations[id] = HeroRelationType.SPOUSE;
            }
            if (spouses.Hero?.GetValue(hero) is NativeBondList entries)
                for (var i = 0; i < entries.Count; i++)
                    if (!string.IsNullOrWhiteSpace(entries[i]?.PartnerId()))
                        relations[entries[i].PartnerId()] = HeroRelationType.SPOUSE;
        }

        HashSet<string>? StateIds(PropertyInfo? property)
        {
            if (property == null)
                return null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            switch (property.GetValue(hero.State()))
            {
                case NativeList list:
                    for (var i = 0; i < list.Count; i++)
                        if (!string.IsNullOrWhiteSpace(list[i]))
                            ids.Add(list[i]);
                    break;
                case NativeDict dict:
                    foreach (var entry in dict)
                        if (!string.IsNullOrWhiteSpace(entry.Key))
                            ids.Add(entry.Key);
                    break;
                default:
                    return ids;
            }
            return ids;
        }

        void AddHostileLevels()
        {
            if (hero.State() is not { } state ||
                relationLevels == null ||
                !RuntimeFieldMatcher.TryGetValue<NativeDict>(relationLevels, state, out var levels) ||
                levels == null)
            {
                return;
            }
            foreach (var entry in levels)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || entry.Value is < -3 or > -2)
                    continue;
                if (!relations.TryGetValue(entry.Key, out var existing) ||
                    existing is HeroRelationType.STRANGER or HeroRelationType.ACQUAINTED
                        or HeroRelationType.FRIEND or HeroRelationType.CLOSE_FRIEND or HeroRelationType.RIVAL)
                {
                    relations[entry.Key] = HeroRelationType.HOSTILE;
                }
            }
        }
    }

    /// <summary>
    /// Captures the independent native sources for one hero. Read-only: this
    /// never writes native storage (the existing load-time auto-sweep stays
    /// the only cleanup). Each source is read completely or omitted (null);
    /// a failed read never blocks the other sources and never decodes as an
    /// empty observation. Directional entries are kept per owner: a missing
    /// reverse entry is absent, not zero, and is never synthesized. Returns
    /// null when no source could be read.
    /// </summary>
    public NativeSocialSnapshot? CaptureSocial(
        HeroRecord hero,
        HeroMetadata? baseline,
        string playerId)
    {
        var ownerId = hero.NativeId();
        var playerRelationship = CapturePlayerRelationship(hero, ownerId, playerId);
        var outgoingLevels = CaptureOutgoingLevels(hero, ownerId);
        var specialRelations = CaptureSpecialRelations(hero, baseline, ownerId);

        if (playerRelationship == null && outgoingLevels == null && specialRelations == null)
            return null;

        return new NativeSocialSnapshot(
            PlayerRelationship: playerRelationship,
            OutgoingLevels: outgoingLevels,
            SpecialRelations: specialRelations);
    }

    // Family, sworn, romance and spouse sources collapse to one role per
    // directed partner. If any input is unavailable or a conflict stays
    // unresolved, the owner's whole map is omitted for this tick (the
    // previous confirmed map stands server-side) and the conflict is logged;
    // the other observations above are still sent.
    private IReadOnlyDictionary<string, SpecialRelationType>? CaptureSpecialRelations(
        HeroRecord hero,
        HeroMetadata? baseline,
        string ownerId)
    {
        var inputs = new SpecialRelationsNormalizer.Inputs(
            ownerId,
            baseline?.FamilyRoles,
            CaptureDictIds(() => hero.State()?.SwornBonds()),
            CaptureDictIds(() => hero.State()?.SpouseBonds()),
            CaptureSpouseIds(hero));
        if (SpecialRelationsNormalizer.TryNormalize(inputs, out var resolved, out var diagnostics))
            return resolved;
        foreach (var diagnostic in diagnostics)
            diagnosticLog?.Invoke(
                "BondInterop.CaptureSocial specialRelations omitted: " + diagnostic + ".");
        return null;
    }

    // The player observation is atomic: displayed type text, stage,
    // displayed level, the four counters and the representative score are
    // all read inside this block or the observation is omitted entirely.
    // The type comes from the native type resolver's display text mapped
    // strictly in NativeRelationCodes; unrecognized text (for example an
    // unmapped localization) omits the observation with a diagnostic
    // carrying the raw text, never a guessed or default type. The legacy
    // derived player relation is deliberately not reused here.
    private NativePlayerRelationship? CapturePlayerRelationship(
        HeroRecord hero,
        string ownerId,
        string playerId)
    {
        if (ownerId == playerId)
            return null;
        try
        {
            var displayedType = hero.DisplayedRelationType();
            if (!NativeRelationCodes.TryMapDisplayedType(displayedType, out var type))
            {
                diagnosticLog?.Invoke(
                    $"BondInterop.CaptureSocial playerRelationship omitted for {ownerId}: " +
                    $"unmapped displayed type '{displayedType}'.");
                return null;
            }
            var read = HeroInterop.Read(hero, playerId);
            var metrics = new NativePlayerMetrics(read.Favor, read.Respect, read.Gratitude, read.Approval);
            return new NativePlayerRelationship(
                type,
                NativeRelationCodes.MapStage(hero.RelationStageCode()),
                NativeRelationCodes.MapLevel(hero.PlayerRelationLevel()),
                metrics,
                hero.RepresentativeScore(playerId));
        }
        catch (Exception ex)
        {
            diagnosticLog?.Invoke(
                $"BondInterop.CaptureSocial playerRelationship unavailable for {ownerId}: " +
                $"{ex.GetType().Name}: {ex.Message}");
            return null;
        }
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

    public bool Apply(HeroRecord first, HeroRecord second, HeroRelationType type, Action<string>? log = null)
    {
        var binding = type is HeroRelationType.SPOUSE or HeroRelationType.LOVER ? spouses : sworn;
        var rawA = binding?.State?.GetValue(first.State());
        var rawB = binding?.State?.GetValue(second.State());
        var heroA = binding?.Hero?.GetValue(first) as NativeBondList;
        var heroB = binding?.Hero?.GetValue(second) as NativeBondList;

        var firstFavor = Math.Max(100, first.Favor(second.NativeId()));
        var secondFavor = Math.Max(100, second.Favor(first.NativeId()));
        var isSwornBond = type is HeroRelationType.SWORN_BOND or HeroRelationType.SWORN_SIBLING;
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
        // both, so mirror the write there best-effort. LOVER intentionally
        // skips the mirror: the dictionary entry alone derives the native
        // Lover kind, the list entry is what promotes it to Spouse.
        if (type == HeroRelationType.SPOUSE && binding?.SecondaryState is { } secondary)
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

    public bool NormalizeSworn(HeroRecord first, HeroRecord second, Action<string>? log = null, bool promoteLevel = true)
    {
        var firstBonds = first.State()?.SwornBonds();
        var secondBonds = second.State()?.SwornBonds();
        if (firstBonds == null || secondBonds == null ||
            !firstBonds.TryGetValue(second.NativeId(), out var firstValue) ||
            !secondBonds.TryGetValue(first.NativeId(), out var secondValue))
        {
            log?.Invoke($"BondInterop.NormalizeSworn failed: bond missing {first.NativeId()}<->{second.NativeId()}.");
            return false;
        }

        // The player path keeps the high ceremony value (800 on the
        // known-good player pair). The NPC path keeps the value Apply
        // wrote: native NPC sworn pairs carry 100 and render once in the
        // connections panel, while 800 makes the panel add a best-friend
        // entry beside the sworn one when it recomputes on navigation.
        var bonded = promoteLevel
            ? Math.Max(800, Math.Max(firstValue, secondValue))
            : Math.Max(firstValue, secondValue);
        firstBonds[second.NativeId()] = bonded;
        secondBonds[first.NativeId()] = bonded;
        // The connections panel resolves each hero's relation sections
        // through per-kind tier tables (ILJFHKOMGJA scores / BGJEFHOKDCC
        // definition indexes into the BFJLNLIMPPN tier registry).
        // Native sworn pairs sit in tier 6 (score >= 8000) in slot 1;
        // without the stamp a bridge-created pair stays in tier 5 there
        // and the panel lists the partner again under the tier-5 label.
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
        // Promotion is player-path only: creating a level-5 entry for an
        // NPC pair makes the native connections panel list the partner a
        // second time as Best Friend (native metadata sworn pairs carry
        // no level entry and render once).
        if (promoteLevel)
        {
            PromoteLevel(first, second.NativeId());
            PromoteLevel(second, first.NativeId());
        }
        log?.Invoke($"BondInterop.NormalizeSworn {first.NativeId()}<->{second.NativeId()}: " +
            $"bond {firstValue}/{secondValue}->{bonded}/{bonded}, " +
            $"level {LevelOf(first, second.NativeId())}/{LevelOf(second, first.NativeId())}, " +
            $"favor {first.Favor(second.NativeId())}/{second.Favor(first.NativeId())}.");
        SwornBondSaveInterop.TrackPair(first.NativeId(), second.NativeId());
        return true;
    }

    // Priority Spouse > Lover > Sworn: a stale sworn entry must not survive
    // a spouse/lover bond between the same pair (the panel then lists the
    // partner twice, once per bond). Removal is best-effort per direction.
    public void ClearSworn(HeroRecord first, HeroRecord second, Action<string>? log = null)
    {
        var removed = false;
        try { removed |= first.State()?.SwornBonds()?.Remove(second.NativeId()) == true; }
        catch (Exception) { }
        try { removed |= second.State()?.SwornBonds()?.Remove(first.NativeId()) == true; }
        catch (Exception) { }
        if (removed)
            log?.Invoke($"BondInterop.ClearSworn {first.NativeId()}<->{second.NativeId()}: removed stale sworn entries.");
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

    private static void PromoteLevel(HeroRecord hero, string otherId)
    {
        var levels = hero.State()?.RelationLevels();
        if (levels == null)
            return;
        if (!levels.TryGetValue(otherId, out var level) || level < 5)
            levels[otherId] = 5;
    }

    internal static void SetBrotherCategory(HeroRecord hero) => SetStageCategory(hero, "Brother");

    internal static void SetStageCategory(HeroRecord hero, string stageName)
    {
        if (hero.NativeId() == WorldInterop.Player?.Id)
            return;
        var property = NativeHeroBindings.RelationStageProperty();
        if (property == null)
            return;
        try { property.SetValue(hero, Enum.Parse(property.PropertyType, stageName)); }
        catch (Exception) { }
    }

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
        Read(first, null).GetValueOrDefault(second.NativeId()) == HeroRelationType.SPOUSE ||
        Read(second, null).GetValueOrDefault(first.NativeId()) == HeroRelationType.SPOUSE;

    public bool AreLovers(HeroRecord first, HeroRecord second) =>
        Read(first, null).GetValueOrDefault(second.NativeId()) == HeroRelationType.LOVER ||
        Read(second, null).GetValueOrDefault(first.NativeId()) == HeroRelationType.LOVER;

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
