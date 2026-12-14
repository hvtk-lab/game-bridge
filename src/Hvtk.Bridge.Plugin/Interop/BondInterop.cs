using Hvtk.Bridge.Wire;
using System.Reflection;
using NativeList = Il2CppSystem.Collections.Generic.List<string>;
using NativeBondList = Il2CppSystem.Collections.Generic.List<BLMMJJOKCIG>;

namespace Hvtk.Bridge.Game.Interop;

internal sealed class BondInterop
{
    private readonly GameMetadata metadata;
    private Binding? sworn;
    private Binding? spouses;

    private sealed record Binding(PropertyInfo? State, PropertyInfo? Hero);

    public BondInterop(GameMetadata metadata) => this.metadata = metadata;

    public void Discover(IReadOnlyList<string> heroIds)
    {
        sworn = Find(HeroRelationType.SWORN_SIBLING, heroIds, null);
        spouses = Find(HeroRelationType.SPOUSE, heroIds, sworn);
    }

    private Binding Find(HeroRelationType type, IReadOnlyList<string> ids, Binding? excluded)
    {
        var nativeSamples = new List<(COAEICEFHJA Hero, string Partner)>();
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
                    nativeSamples.Add((gameHero, partner));
            }
            if (nativeSamples.Count >= 12)
                break;
        }

        var state = Match(typeof(DCPAPDEEPKC), typeof(NativeList), excluded?.State, property =>
            nativeSamples.Count(sample => property.GetValue(sample.Hero.AMPFPDCFKML) is NativeList list
                && list.Contains(sample.Partner)));
        var heroList = Match(typeof(COAEICEFHJA), typeof(NativeBondList), excluded?.Hero, property =>
            nativeSamples.Count(sample => property.GetValue(sample.Hero) is NativeBondList list
                && Contains(list, sample.Partner)));
        return new Binding(state, heroList);
    }

    private static PropertyInfo? Match(Type owner, Type listType, PropertyInfo? excluded, Func<PropertyInfo, int> matches)
    {
        var candidates = owner.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == listType && p.CanRead && p != excluded)
            .Select(p => (Property: p, Score: matches(p)))
            .Where(p => p.Score >= 2)
            .OrderByDescending(p => p.Score)
            .Take(2)
            .ToArray();
        return candidates.Length == 0 || (candidates.Length == 2 && candidates[0].Score == candidates[1].Score)
            ? null : candidates[0].Property;
    }

    public Dictionary<string, HeroRelationType> Read(COAEICEFHJA hero, HeroMetadata? baseline)
    {
        var relations = baseline == null
            ? new Dictionary<string, HeroRelationType>(StringComparer.Ordinal)
            : new Dictionary<string, HeroRelationType>(baseline.Relations, StringComparer.Ordinal);
        Add(sworn, HeroRelationType.SWORN_SIBLING);
        Add(spouses, HeroRelationType.SPOUSE);
        relations.Remove(hero.GNBJMIDPNMF);
        return relations;

        void Add(Binding? binding, HeroRelationType type)
        {
            if (binding?.State?.GetValue(hero.AMPFPDCFKML) is NativeList state)
                for (var i = 0; i < state.Count; i++)
                    if (!string.IsNullOrWhiteSpace(state[i]))
                        relations[state[i]] = type;
            if (binding?.Hero?.GetValue(hero) is NativeBondList entries)
                for (var i = 0; i < entries.Count; i++)
                    if (!string.IsNullOrWhiteSpace(entries[i]?.GNBJMIDPNMF))
                        relations[entries[i].GNBJMIDPNMF] = type;
        }
    }

    public bool Apply(COAEICEFHJA first, COAEICEFHJA second, HeroRelationType type)
    {
        var binding = type == HeroRelationType.SPOUSE ? spouses : sworn;
        var stateA = binding?.State?.GetValue(first.AMPFPDCFKML) as NativeList;
        var stateB = binding?.State?.GetValue(second.AMPFPDCFKML) as NativeList;
        var heroA = binding?.Hero?.GetValue(first) as NativeBondList;
        var heroB = binding?.Hero?.GetValue(second) as NativeBondList;
        // Both heroes must expose the persistent relation list before either is changed.
        if (stateA == null || stateB == null)
            return false;

        AddState(stateA, second.GNBJMIDPNMF);
        AddState(stateB, first.GNBJMIDPNMF);
        AddHero(heroA, second.GNBJMIDPNMF);
        AddHero(heroB, first.GNBJMIDPNMF);
        return stateA.Contains(second.GNBJMIDPNMF) && stateB.Contains(first.GNBJMIDPNMF);
    }

    private static void AddState(NativeList list, string id)
    {
        if (!list.Contains(id))
            list.Add(id);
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
