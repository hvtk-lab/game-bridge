using Hvtk.Bridge.Wire;
using System.Reflection;
using NativeList = Il2CppSystem.Collections.Generic.List<string>;
using NativeDict = Il2CppSystem.Collections.Generic.Dictionary<string, int>;
using NativeBondList = Il2CppSystem.Collections.Generic.List<BLMMJJOKCIG>;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Game.Interop.World;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal sealed class BondInterop
{
    private const int MaxSamples = 12;
    private static readonly Type[] StatePropertyTypes = { typeof(NativeList), typeof(NativeDict) };

    private readonly GameMetadata metadata;
    private Binding? sworn;
    private Binding? spouses;
    private PropertyInfo? relationLevels;

    private sealed record Binding(PropertyInfo? State, PropertyInfo? Hero);

    public BondBindingHealth? SwornHealth { get; private set; }
    public BondBindingHealth? SpouseHealth { get; private set; }
    public BondBindingHealth? RelationLevelHealth { get; private set; }

    public BondInterop(GameMetadata metadata) => this.metadata = metadata;

    public void Discover(IReadOnlyList<string> heroIds, Action<string>? log = null)
    {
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
        IReadOnlyList<(COAEICEFHJA Hero, string Partner)>? cachedFallbackSamples = null;
        IReadOnlyList<(COAEICEFHJA Hero, string Partner)> GetFallbackSamples() =>
            cachedFallbackSamples ??= type == HeroRelationType.SWORN_BOND
                ? CollectSwornFallbackSamples(ids, metadataSamples, excluded)
                : CollectSpouseFallbackSamples(ids, metadataSamples);

        var excludedState = excluded?.State == null ? Array.Empty<PropertyInfo>() : new[] { excluded.State };
        var stateMatch = RuntimeFieldMatcher.DiscoverProperty(
            typeof(DCPAPDEEPKC),
            StatePropertyTypes,
            metadataSamples,
            static (property, sample) => MatchesState(property, sample.Hero.AMPFPDCFKML, sample.Partner),
            excludedState,
            GetFallbackSamples);

        var heroMatch = RuntimeFieldMatcher.DiscoverProperty(
            typeof(COAEICEFHJA),
            typeof(NativeBondList),
            metadataSamples,
            static (property, sample) => MatchesHeroList(property, sample.Hero, sample.Partner),
            excluded?.Hero,
            GetFallbackSamples);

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
            $"metaSamples={metadataSamples.Count}, " +
            $"state={stateMatch.Property?.Name ?? "<none>"} ({stateMatch.Property?.PropertyType.Name ?? "-"}, " +
            $"{RuntimeFieldMatcher.FormatMode(stateMatch.Mode)}, score={stateMatch.Score}/{stateMatch.SampleCount}) [{stateMatch.Diagnostics}], " +
            $"hero={heroMatch.Property?.Name ?? "<none>"} ({RuntimeFieldMatcher.FormatMode(heroMatch.Mode)}, " +
            $"score={heroMatch.Score}/{heroMatch.SampleCount}) [{heroMatch.Diagnostics}]");

        return new Binding(stateMatch.Property, heroMatch.Property);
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
        IReadOnlyList<(COAEICEFHJA Hero, string Partner, int Code)>? cachedFallbackSamples = null;
        IReadOnlyList<(COAEICEFHJA Hero, string Partner, int Code)> GetFallbackSamples() =>
            cachedFallbackSamples ??= CollectRelationLevelFallbackSamples(ids, metadataSamples, excluded);

        var match = RuntimeFieldMatcher.DiscoverProperty(
            typeof(DCPAPDEEPKC),
            new[] { typeof(NativeDict) },
            metadataSamples,
            static (property, sample) => MatchesRelationLevel(property, sample.Hero.AMPFPDCFKML, sample.Partner, sample.Code),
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

    private List<(COAEICEFHJA Hero, string Partner, int Code)> CollectRelationLevelMetadataSamples(IReadOnlyList<string> ids)
    {
        var negativeSamples = new List<(COAEICEFHJA Hero, string Partner, int Code)>();
        var positiveSamples = new List<(COAEICEFHJA Hero, string Partner, int Code)>();
        foreach (var id in ids)
        {
            if (!metadata.Heroes.TryGetValue(id, out var hero) || hero.HistoricalAffinity.Count == 0)
                continue;
            var gameHero = WorldInterop.FindHero(id);
            if (gameHero?.AMPFPDCFKML == null)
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
        var combined = new List<(COAEICEFHJA Hero, string Partner, int Code)>(MaxSamples);
        var half = MaxSamples / 2;
        var negativeTake = Math.Min(negativeSamples.Count, Math.Max(half, MaxSamples - positiveSamples.Count));
        for (var i = 0; i < negativeTake; i++)
            combined.Add(negativeSamples[i]);
        for (var i = 0; i < positiveSamples.Count && combined.Count < MaxSamples; i++)
            combined.Add(positiveSamples[i]);
        return combined;
    }

    private static List<(COAEICEFHJA Hero, string Partner, int Code)> CollectRelationLevelFallbackSamples(
        IReadOnlyList<string> ids,
        IReadOnlyList<(COAEICEFHJA Hero, string Partner, int Code)> metadataSamples,
        PropertyInfo[] excluded)
    {
        var samples = new List<(COAEICEFHJA Hero, string Partner, int Code)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var sample in metadataSamples)
        {
            var heroId = sample.Hero.GNBJMIDPNMF;
            if (!string.IsNullOrWhiteSpace(heroId) && !string.IsNullOrWhiteSpace(sample.Partner) &&
                seen.Add((heroId, sample.Partner)))
            {
                samples.Add(sample);
            }
            if (samples.Count >= MaxSamples)
                return samples;
        }

        var dictCandidates = RuntimeFieldMatcher.CandidateProperties(typeof(DCPAPDEEPKC), new[] { typeof(NativeDict) }, excluded);
        foreach (var id in ids)
        {
            if (samples.Count >= MaxSamples)
                break;
            var hero = WorldInterop.FindHero(id);
            if (hero?.AMPFPDCFKML == null)
                continue;

            var partnerIds = CollectCandidatePartnerIds(hero, dictCandidates, Array.Empty<PropertyInfo>());
            foreach (var partnerId in partnerIds)
            {
                if (partnerId == id)
                    continue;
                if (hero.KKOJJNOMPCC(partnerId) < 0 || hero.KADGIEPFBMH(partnerId))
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

    private static bool MatchesRelationLevel(PropertyInfo property, DCPAPDEEPKC? state, string partnerId, int code)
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

    private List<(COAEICEFHJA Hero, string Partner)> CollectMetadataSamples(HeroRelationType type, IReadOnlyList<string> ids)
    {
        var samples = new List<(COAEICEFHJA Hero, string Partner)>();
        foreach (var id in ids)
        {
            if (!metadata.Heroes.TryGetValue(id, out var hero))
                continue;
            var gameHero = WorldInterop.FindHero(id);
            if (gameHero?.AMPFPDCFKML == null)
                continue;
            foreach (var (partner, relation) in hero.Relations)
            {
                if (relation == type)
                    samples.Add((gameHero, partner));
                if (samples.Count >= MaxSamples)
                    return samples;
            }
        }
        return samples;
    }

    private static List<(COAEICEFHJA Hero, string Partner)> CollectSwornFallbackSamples(
        IReadOnlyList<string> ids,
        IReadOnlyList<(COAEICEFHJA Hero, string Partner)> metadataSamples,
        Binding? excluded)
    {
        var samples = new List<(COAEICEFHJA Hero, string Partner)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var sample in metadataSamples)
        {
            var heroId = sample.Hero.GNBJMIDPNMF;
            if (!string.IsNullOrWhiteSpace(heroId) && !string.IsNullOrWhiteSpace(sample.Partner) &&
                seen.Add((heroId, sample.Partner)))
            {
                samples.Add(sample);
            }
            if (!string.IsNullOrWhiteSpace(heroId) &&
                WorldInterop.FindHero(sample.Partner) is { AMPFPDCFKML: not null } partnerHero &&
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
        var stateCandidates = RuntimeFieldMatcher.CandidateProperties(typeof(DCPAPDEEPKC), StatePropertyTypes, excludedState);
        var heroCandidates = RuntimeFieldMatcher.CandidateProperties(typeof(COAEICEFHJA), new[] { typeof(NativeBondList) }, excludedHero);

        foreach (var id in ids)
        {
            if (samples.Count >= MaxSamples)
                break;
            var hero = WorldInterop.FindHero(id);
            if (hero?.AMPFPDCFKML == null)
                continue;

            var partnerIds = CollectCandidatePartnerIds(hero, stateCandidates, heroCandidates);
            foreach (var partnerId in partnerIds)
            {
                if (partnerId == id || !IsBrothership(hero, partnerId))
                    continue;
                if (seen.Add((id, partnerId)))
                    samples.Add((hero, partnerId));
                if (samples.Count < MaxSamples &&
                    WorldInterop.FindHero(partnerId) is { AMPFPDCFKML: not null } partnerHero &&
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

    private static List<(COAEICEFHJA Hero, string Partner)> CollectSpouseFallbackSamples(
        IReadOnlyList<string> ids,
        IReadOnlyList<(COAEICEFHJA Hero, string Partner)> metadataSamples)
    {
        var samples = new List<(COAEICEFHJA Hero, string Partner)>();
        var seen = new HashSet<(string HeroId, string PartnerId)>();
        foreach (var sample in metadataSamples)
        {
            var heroId = sample.Hero.GNBJMIDPNMF;
            if (!string.IsNullOrWhiteSpace(heroId) && !string.IsNullOrWhiteSpace(sample.Partner) &&
                seen.Add((heroId, sample.Partner)))
            {
                samples.Add(sample);
            }
            if (samples.Count >= MaxSamples)
                return samples;
        }

        var player = WorldInterop.Player;
        if (player is not { HasState: true } || string.IsNullOrWhiteSpace(player.Id))
            return samples;

        foreach (var id in ids)
        {
            if (samples.Count >= MaxSamples)
                break;
            if (id == player.Id || !HeroInterop.IsNativePlayerSpouse(id))
                continue;
            if (seen.Add((player.Id, id)))
                samples.Add((player.Native, id));
            if (samples.Count < MaxSamples &&
                WorldInterop.FindHero(id) is { AMPFPDCFKML: not null } spouseHero &&
                seen.Add((id, player.Id)))
            {
                samples.Add((spouseHero, player.Id));
            }
        }
        return samples;
    }

    private static HashSet<string> CollectCandidatePartnerIds(
        COAEICEFHJA hero,
        PropertyInfo[] stateCandidates,
        PropertyInfo[] heroCandidates)
    {
        var partners = new HashSet<string>(StringComparer.Ordinal);
        var state = hero.AMPFPDCFKML;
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
                if (!string.IsNullOrWhiteSpace(list[j]?.GNBJMIDPNMF))
                    partners.Add(list[j].GNBJMIDPNMF);
        }
        return partners;
    }

    private static bool IsBrothership(COAEICEFHJA hero, string partnerId)
    {
        var value = 0;
        return hero.AEGOGDEFHJD(partnerId, ref value) == NOEGKGAGHIA.Brothership;
    }

    private static bool MatchesState(PropertyInfo property, DCPAPDEEPKC? state, string partnerId)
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

    private static bool MatchesHeroList(PropertyInfo property, COAEICEFHJA hero, string partnerId) =>
        RuntimeFieldMatcher.TryGetValue<NativeBondList>(property, hero, out var list) &&
        list != null &&
        Contains(list, partnerId);

    public Dictionary<string, HeroRelationType> Read(COAEICEFHJA hero, HeroMetadata? baseline)
    {
        var relations = baseline == null
            ? new Dictionary<string, HeroRelationType>(StringComparer.Ordinal)
            : new Dictionary<string, HeroRelationType>(baseline.Relations, StringComparer.Ordinal);
        Add(sworn, HeroRelationType.SWORN_BOND);
        Add(spouses, HeroRelationType.SPOUSE);
        AddHostileLevels();
        relations.Remove(hero.GNBJMIDPNMF);
        return relations;

        void Add(Binding? binding, HeroRelationType type)
        {
            var rawState = binding?.State?.GetValue(hero.AMPFPDCFKML);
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
                    if (!string.IsNullOrWhiteSpace(entries[i]?.GNBJMIDPNMF))
                        relations[entries[i].GNBJMIDPNMF] = type;
        }

        void AddHostileLevels()
        {
            if (hero.AMPFPDCFKML is not { } state ||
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

    public bool Apply(COAEICEFHJA first, COAEICEFHJA second, HeroRelationType type, Action<string>? log = null)
    {
        var binding = type == HeroRelationType.SPOUSE ? spouses : sworn;
        var rawA = binding?.State?.GetValue(first.AMPFPDCFKML);
        var rawB = binding?.State?.GetValue(second.AMPFPDCFKML);
        var heroA = binding?.Hero?.GetValue(first) as NativeBondList;
        var heroB = binding?.Hero?.GetValue(second) as NativeBondList;

        if (rawA is NativeList stateA && rawB is NativeList stateB)
        {
            AddState(stateA, second.GNBJMIDPNMF);
            AddState(stateB, first.GNBJMIDPNMF);
            AddHero(heroA, second.GNBJMIDPNMF);
            AddHero(heroB, first.GNBJMIDPNMF);
            return stateA.Contains(second.GNBJMIDPNMF) && stateB.Contains(first.GNBJMIDPNMF);
        }

        if (rawA is NativeDict dictA && rawB is NativeDict dictB)
        {
            var firstFavor = Math.Max(100, first.AEGOGDEFHJD(second.GNBJMIDPNMF));
            var secondFavor = Math.Max(100, second.AEGOGDEFHJD(first.GNBJMIDPNMF));
            var sworn = type is HeroRelationType.SWORN_BOND or HeroRelationType.SWORN_SIBLING;
            AddDict(dictA, second.GNBJMIDPNMF, sworn ? Math.Max(firstFavor, secondFavor) : firstFavor);
            AddDict(dictB, first.GNBJMIDPNMF, sworn ? Math.Max(firstFavor, secondFavor) : secondFavor);
            AddHero(heroA, second.GNBJMIDPNMF);
            AddHero(heroB, first.GNBJMIDPNMF);
            return dictA.ContainsKey(second.GNBJMIDPNMF) && dictB.ContainsKey(first.GNBJMIDPNMF);
        }

        log?.Invoke($"BondInterop.Apply({type}) failed: stateProp={binding?.State?.Name ?? "<none>"}, " +
            $"heroProp={binding?.Hero?.Name ?? "<none>"}, " +
            $"rawA={rawA?.GetType().Name ?? "null"} ({first.GNBJMIDPNMF}), " +
            $"rawB={rawB?.GetType().Name ?? "null"} ({second.GNBJMIDPNMF})");
        return false;
    }

    public bool NormalizeSworn(COAEICEFHJA first, COAEICEFHJA second, Action<string>? log = null)
    {
        var firstBonds = first.AMPFPDCFKML?.CBNFNNLDMML;
        var secondBonds = second.AMPFPDCFKML?.CBNFNNLDMML;
        if (firstBonds == null || secondBonds == null ||
            !firstBonds.TryGetValue(second.GNBJMIDPNMF, out var firstValue) ||
            !secondBonds.TryGetValue(first.GNBJMIDPNMF, out var secondValue))
        {
            log?.Invoke($"BondInterop.NormalizeSworn failed: bond missing {first.GNBJMIDPNMF}<->{second.GNBJMIDPNMF}.");
            return false;
        }

        var bonded = Math.Max(firstValue, secondValue);
        firstBonds[second.GNBJMIDPNMF] = bonded;
        secondBonds[first.GNBJMIDPNMF] = bonded;
        PromoteLevel(first, second.GNBJMIDPNMF);
        PromoteLevel(second, first.GNBJMIDPNMF);
        SetBrotherCategory(first);
        SetBrotherCategory(second);
        log?.Invoke($"BondInterop.NormalizeSworn {first.GNBJMIDPNMF}<->{second.GNBJMIDPNMF}: " +
            $"bond {firstValue}/{secondValue}->{bonded}/{bonded}, " +
            $"level {LevelOf(first, second.GNBJMIDPNMF)}/{LevelOf(second, first.GNBJMIDPNMF)}.");
        SwornBondSaveInterop.TrackPair(first.GNBJMIDPNMF, second.GNBJMIDPNMF);
        return true;
    }

    private static int? LevelOf(COAEICEFHJA hero, string otherId) =>
        hero.AMPFPDCFKML?.CDGIJNJECOF?.TryGetValue(otherId, out var level) == true ? level : null;

    private static void PromoteLevel(COAEICEFHJA hero, string otherId)
    {
        var levels = hero.AMPFPDCFKML?.CDGIJNJECOF;
        if (levels == null)
            return;
        if (!levels.TryGetValue(otherId, out var level) || level < 5)
            levels[otherId] = 5;
    }

    internal static void SetBrotherCategory(COAEICEFHJA hero)
    {
        if (hero.GNBJMIDPNMF == WorldInterop.Player?.Id)
            return;
        var property = typeof(COAEICEFHJA).GetProperty("EIFHBOLCBLH");
        if (property == null)
            return;
        try { property.SetValue(hero, Enum.Parse(property.PropertyType, "Brother")); }
        catch (Exception) { }
    }

    public bool HasAnySpouse(COAEICEFHJA hero)
    {
        var raw = spouses?.State?.GetValue(hero.AMPFPDCFKML);
        if (raw is NativeList list && list.Count > 0)
            return true;
        if (raw is NativeDict dict && dict.Count > 0)
            return true;
        return spouses?.Hero?.GetValue(hero) is NativeBondList entries && entries.Count > 0;
    }

    public bool AreSpouses(COAEICEFHJA first, COAEICEFHJA second) =>
        Read(first, null).GetValueOrDefault(second.GNBJMIDPNMF) == HeroRelationType.SPOUSE ||
        Read(second, null).GetValueOrDefault(first.GNBJMIDPNMF) == HeroRelationType.SPOUSE;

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
            list.Add(new BLMMJJOKCIG { GNBJMIDPNMF = id, CCEPLGKOGKF = 1000 });
    }

    private static bool Contains(NativeBondList list, string id)
    {
        for (var i = 0; i < list.Count; i++)
            if (list[i]?.GNBJMIDPNMF == id)
                return true;
        return false;
    }
}
