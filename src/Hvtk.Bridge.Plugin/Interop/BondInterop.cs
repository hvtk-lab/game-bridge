using Hvtk.Bridge.Wire;
using System.Reflection;
using NativeList = Il2CppSystem.Collections.Generic.List<string>;
using NativeDict = Il2CppSystem.Collections.Generic.Dictionary<string, int>;
using NativeBondList = Il2CppSystem.Collections.Generic.List<BLMMJJOKCIG>;

namespace Hvtk.Bridge.Game.Interop;

internal sealed class BondInterop
{
    private readonly GameMetadata metadata;
    private Binding? sworn;
    private Binding? spouses;
    private PlayerStageBinding? playerStage;

    private sealed record Binding(PropertyInfo? State, PropertyInfo? Hero);

    private sealed record PlayerStageBinding(
        PropertyInfo Property,
        object Brother,
        int BrotherValue,
        object Couple,
        int CoupleValue,
        object GirlFriend,
        int GirlFriendValue);

    public BondInterop(GameMetadata metadata) => this.metadata = metadata;

    public void Discover(IReadOnlyList<string> heroIds, Action<string>? log = null)
    {
        sworn = Find(HeroRelationType.SWORN_SIBLING, heroIds, null, log);
        spouses = Find(HeroRelationType.SPOUSE, heroIds, sworn, log);
        playerStage = FindPlayerStage(log);
    }

    private static PlayerStageBinding? FindPlayerStage(Action<string>? log)
    {
        foreach (var prop in typeof(COAEICEFHJA).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead || !prop.CanWrite || !prop.PropertyType.IsEnum)
                continue;
            var names = Enum.GetNames(prop.PropertyType);
            if (!names.Contains("Brother") || !names.Contains("Couple")
                || !names.Contains("GirlFriend") || !names.Contains("BestFriend"))
                continue;
            var brother = Enum.Parse(prop.PropertyType, "Brother");
            var couple = Enum.Parse(prop.PropertyType, "Couple");
            var girlFriend = Enum.Parse(prop.PropertyType, "GirlFriend");
            log?.Invoke($"BondInterop.Discover(PlayerStage): property={prop.Name} ({prop.PropertyType.Name})");
            return new PlayerStageBinding(
                prop,
                brother, Convert.ToInt32(brother),
                couple, Convert.ToInt32(couple),
                girlFriend, Convert.ToInt32(girlFriend));
        }

        log?.Invoke("BondInterop.Discover(PlayerStage): <none>");
        return null;
    }

    private Binding Find(HeroRelationType type, IReadOnlyList<string> ids, Binding? excluded, Action<string>? log)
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
                && list.Contains(sample.Partner)), out var stateDiag);
        if (state == null)
        {
            state = Match(typeof(DCPAPDEEPKC), typeof(NativeDict), excluded?.State, property =>
                nativeSamples.Count(sample => property.GetValue(sample.Hero.AMPFPDCFKML) is NativeDict dict
                    && dict.ContainsKey(sample.Partner)), out var dictDiag);
            stateDiag = $"list:[{stateDiag}] dict:[{dictDiag}]";
        }
        var heroList = Match(typeof(COAEICEFHJA), typeof(NativeBondList), excluded?.Hero, property =>
            nativeSamples.Count(sample => property.GetValue(sample.Hero) is NativeBondList list
                && Contains(list, sample.Partner)), out var heroDiag);
        log?.Invoke($"BondInterop.Discover({type}): samples={nativeSamples.Count}, " +
            $"state={state?.Name ?? "<none>"} ({state?.PropertyType.Name ?? "-"}) [{stateDiag}], " +
            $"hero={heroList?.Name ?? "<none>"} [{heroDiag}]");
        return new Binding(state, heroList);
    }

    private static PropertyInfo? Match(Type owner, Type listType, PropertyInfo? excluded, Func<PropertyInfo, int> matches, out string diag)
    {
        var all = owner.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == listType && p.CanRead && p != excluded)
            .Select(p => (Property: p, Score: matches(p)))
            .OrderByDescending(p => p.Score)
            .ToArray();
        diag = string.Join(", ", all.Take(5).Select(c => $"{c.Property.Name}={c.Score}"));
        var candidates = all.Where(p => p.Score >= 2).Take(2).ToArray();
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
    }

    public bool Apply(COAEICEFHJA first, COAEICEFHJA second, HeroRelationType type, string? playerId = null, Action<string>? log = null)
    {
        var binding = type == HeroRelationType.SPOUSE ? spouses : sworn;
        var rawA = binding?.State?.GetValue(first.AMPFPDCFKML);
        var rawB = binding?.State?.GetValue(second.AMPFPDCFKML);
        var heroA = binding?.Hero?.GetValue(first) as NativeBondList;
        var heroB = binding?.Hero?.GetValue(second) as NativeBondList;

        var applied = false;
        if (rawA is NativeList stateA && rawB is NativeList stateB)
        {
            AddState(stateA, second.GNBJMIDPNMF);
            AddState(stateB, first.GNBJMIDPNMF);
            AddHero(heroA, second.GNBJMIDPNMF);
            AddHero(heroB, first.GNBJMIDPNMF);
            applied = stateA.Contains(second.GNBJMIDPNMF) && stateB.Contains(first.GNBJMIDPNMF);
        }
        else if (rawA is NativeDict dictA && rawB is NativeDict dictB)
        {
            AddDict(dictA, second.GNBJMIDPNMF, Math.Max(100, first.AEGOGDEFHJD(second.GNBJMIDPNMF)));
            AddDict(dictB, first.GNBJMIDPNMF, Math.Max(100, second.AEGOGDEFHJD(first.GNBJMIDPNMF)));
            AddHero(heroA, second.GNBJMIDPNMF);
            AddHero(heroB, first.GNBJMIDPNMF);
            applied = dictA.ContainsKey(second.GNBJMIDPNMF) && dictB.ContainsKey(first.GNBJMIDPNMF);
        }
        else
        {
            log?.Invoke($"BondInterop.Apply({type}) failed: stateProp={binding?.State?.Name ?? "<none>"}, " +
                $"heroProp={binding?.Hero?.Name ?? "<none>"}, " +
                $"rawA={rawA?.GetType().Name ?? "null"} ({first.GNBJMIDPNMF}), " +
                $"rawB={rawB?.GetType().Name ?? "null"} ({second.GNBJMIDPNMF})");
            return false;
        }

        if (applied && !string.IsNullOrWhiteSpace(playerId))
        {
            if (string.Equals(first.GNBJMIDPNMF, playerId, StringComparison.Ordinal))
                SyncPlayerRelationStage(second, type, log);
            else if (string.Equals(second.GNBJMIDPNMF, playerId, StringComparison.Ordinal))
                SyncPlayerRelationStage(first, type, log);
        }

        return applied;
    }

    public int HealPlayerBondStages(string playerId, IReadOnlyList<string> heroIds, Action<string>? log = null)
    {
        if (playerStage == null || string.IsNullOrWhiteSpace(playerId))
            return 0;

        var healed = 0;
        foreach (var id in heroIds)
        {
            if (string.Equals(id, playerId, StringComparison.Ordinal))
                continue;
            var hero = WorldInterop.FindHero(id);
            if (hero?.AMPFPDCFKML == null)
                continue;
            if (HasNativeBond(hero, spouses, playerId) && SyncPlayerRelationStage(hero, HeroRelationType.SPOUSE, log))
                healed++;
            else if (HasNativeBond(hero, sworn, playerId) && SyncPlayerRelationStage(hero, HeroRelationType.SWORN_SIBLING, log))
                healed++;
        }

        if (healed > 0)
            log?.Invoke($"BondInterop.HealPlayerBondStages: healed {healed} hero(es) for player {playerId}.");
        return healed;
    }

    private bool SyncPlayerRelationStage(COAEICEFHJA npc, HeroRelationType type, Action<string>? log)
    {
        if (playerStage == null)
            return false;
        var currentObj = playerStage.Property.GetValue(npc);
        if (currentObj == null)
            return false;
        var current = Convert.ToInt32(currentObj);
        object? target = type switch
        {
            HeroRelationType.SWORN_SIBLING when current < playerStage.BrotherValue => playerStage.Brother,
            HeroRelationType.SPOUSE when current < playerStage.CoupleValue => playerStage.Couple,
            HeroRelationType.LOVER when current < playerStage.BrotherValue => playerStage.GirlFriend,
            _ => null,
        };
        if (target == null)
            return false;

        playerStage.Property.SetValue(npc, target);
        try
        {
            npc.CMPHILOMNMC();
        }
        catch (Exception ex)
        {
            log?.Invoke($"BondInterop.SyncPlayerRelationStage: CMPHILOMNMC failed for {npc.GNBJMIDPNMF}: {ex.Message}");
        }

        log?.Invoke($"BondInterop.SyncPlayerRelationStage: {npc.GNBJMIDPNMF} {currentObj} -> {target} ({type}).");
        return true;
    }

    private static bool HasNativeBond(COAEICEFHJA hero, Binding? binding, string partnerId)
    {
        var raw = binding?.State?.GetValue(hero.AMPFPDCFKML);
        if (raw is NativeList list && list.Contains(partnerId))
            return true;
        if (raw is NativeDict dict && dict.ContainsKey(partnerId))
            return true;
        return binding?.Hero?.GetValue(hero) is NativeBondList entries && Contains(entries, partnerId);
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
