using System.Reflection;
using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;
using HeroRecord = COAEICEFHJA;
using BondState = DCPAPDEEPKC;
using NativeList = Il2CppSystem.Collections.Generic.List<string>;
using NativeDict = Il2CppSystem.Collections.Generic.Dictionary<string, int>;
using NativeBondList = Il2CppSystem.Collections.Generic.List<BLMMJJOKCIG>;

namespace Hvtk.Bridge.Game.Interop.Bonds;

// Read-only probes. Never use a diagnostic value as a fallback for a wire observation.
internal sealed class SocialDiagnostics
{
    private readonly Dictionary<string, string> previous = new();
    private readonly DisplaySamples samples = new();
    private readonly HashSet<string> warnings = new();
    private string[] watch = Array.Empty<string>();
    private Action<string>? log;
    private RosterTrace? trace;
    private HeroRecord? profilePlayer;

    public void Reset(Action<string>? sink)
    {
        log = sink;
        previous.Clear();
        warnings.Clear();
        samples.Clear();
        trace = null;
        profilePlayer = null;
#if HVTK_ROSTER_TRACE
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HVTKLab", "diagnostics");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"social-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jsonl");
            trace = new RosterTrace(path);
            Emit($"social_roster_trace path={path}");
        }
        catch (Exception ex) { DisableTrace(ex); }
#endif
        watch = (Environment.GetEnvironmentVariable("HVTK_SOCIAL_WATCH") ?? "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct().Take(8).ToArray();
    }

    public void Begin(int gameDay)
    {
        profilePlayer = null;
        samples.Clear();
        trace?.Begin(gameDay);
    }

    private void DisableTrace(Exception ex)
    {
        trace = null;
        Emit($"social_roster_trace disabled: {ex.GetType().Name}: {ex.Message}");
    }

    public void End()
    {
        profilePlayer = null;
        try { trace?.End(); }
        catch (Exception ex) { DisableTrace(ex); }
        if (log != null)
            Changed("social_display", samples.Summary());
    }

    public void Warn(string message)
    {
        if (warnings.Count < 128 && warnings.Add(message))
            Emit(message);
    }

    private void Emit(string message)
    {
        try { log?.Invoke(message); }
        catch (Exception) { log = null; } // A failed sink must not remove a hero from the snapshot.
    }

    private void Changed(string key, string value)
    {
        if (previous.TryGetValue(key, out var last) && last == value)
            return;
        previous[key] = value;
        Emit($"{key} {value}");
    }

    // A diagnostics failure after a write must never cause a command retry.
    public void ObserveMetrics(HeroRecord npc, string player, AdjustRelationMetrics command, string phase)
    {
        if (trace == null)
            return;
        Emit($"social_metric_command id={command.CommandId} phase={phase} owner={Probe(npc.NativeId)} " +
            $"player={player} requested={command.Delta} actual={Probe(() => HeroInterop.Read(npc, player))} " +
            $"stage={Probe(npc.RelationStageCode)} level={Probe(npc.PlayerRelationLevel)}");
    }

    public void ObservePlayer(HeroRecord hero, string owner, string player, string? label,
        bool stageKnown,
        NativeBondSnapshot? bonds)
    {
        if (log == null && trace == null)
            return;
        var text = (label ?? "<null>").Replace('\r', ' ').Replace('\n', ' ').Trim();
        var sample = samples.Record(text, stageKnown) || watch.Contains(owner);
        if (!sample && trace == null)
            return;
        var bondSummary = FormatPartnerBonds(bonds, player);
        var kind = Probe(() =>
        {
            var score = 0;
            return $"{hero.RelationKind(player, ref score)} kindScore={score}";
        });
        var observation =
            $"label='{text}' stageKnown={stageKnown} bonds={bondSummary} " +
            $"kind={kind} stage={Probe(() => hero.RelationStageCode())} level={Probe(() => hero.PlayerRelationLevel())} " +
            $"repr={Probe(() => hero.RepresentativeScore(player))} metrics={Probe(() => HeroInterop.Read(hero, player))}";
        trace?.Record($"{owner}/player/{player}", observation);
        if (sample)
            Changed($"social_player owner={owner} player={player}", observation);
    }

    public void PlayerReadFailed(string owner, string player, Exception error) =>
        trace?.Record($"{owner}/player/{player}/error", error.GetType().Name);

    public void ObserveProfile(HeroRecord hero, string owner, string player, IReadOnlyList<string>? traits)
    {
        if (trace == null)
            return;
        trace.Record($"{owner}/traits", traits == null ? "unavailable" : Format(traits));
        if (owner == player)
        {
            trace.Record($"{owner}/socialPlayerStat", Probe(hero.SocialPlayerStat));
            return;
        }
        var key = $"{owner}/profile/{player}";
        var distance = Probe(() =>
        {
            profilePlayer ??= WorldInterop.FindHero(player);
            return profilePlayer == null ? "unavailable" : hero.CompatibilityDistanceTo(profilePlayer).ToString();
        });
        trace.Record(key,
            $"respectCap={Probe(hero.RespectCap)} gratitudeCap={Probe(hero.GratitudeCap)} " +
            $"approvalCap={Probe(hero.ApprovalCap)} socialEffectsPct={Probe(hero.SocialEffectsPercent)} " +
            $"favorCapBonus={Probe(hero.HasFavorCapBonus)} compatibilityDistance={distance}");
        var condition = Probe(() =>
        {
            return profilePlayer == null ? "unavailable" :
                ProfileTrace.FriendshipCondition(hero.RelationStageCode(), hero.SameGenderAs(profilePlayer),
                    hero.IsSincere(), hero.LikesFriends(), hero.CautiousWithFriends());
        });
        var cap = Probe(() => ProfileTrace.FriendshipCap(hero.RelationStageCode(),
            hero.PlayerRelationLevel(), hero.HasFavorCapBonus())?.ToString() ?? "not-surveyed");
        trace.Record(key + "/derived", $"friendshipCap={cap} friendship={condition}");
    }

    private static string Probe<T>(Func<T> read)
    {
        try { return read()?.ToString() ?? "unavailable"; }
        catch (Exception ex) { return $"failed({ex.GetType().Name})"; }
    }

    public void ObserveStorage(HeroRecord hero, string owner, NativeBondSnapshot? bonds)
    {
        if (trace != null)
        {
            try
            {
                trace.Record($"{owner}/bonds", FormatAllBonds(bonds));
                RecordCollections(trace, owner + "/hero", hero, HeroCollections.Value);
                RecordCollections(trace, owner + "/state", hero.State(), StateCollections.Value);
            }
            catch (Exception ex)
            {
                trace.Record($"{owner}/storage/error", ex.GetType().Name);
            }
        }
        if (log == null || !watch.Contains(owner))
            return;
        foreach (var partner in watch)
        {
            if (partner == owner)
                continue;
            Changed($"social_storage owner={owner} partner={partner}",
                $"favor={Probe(() => hero.Favor(partner))} repr={Probe(() => hero.RepresentativeScore(partner))} " +
                Probe(() => Describe(hero, partner)));
        }
    }

    private static string FormatPartnerBonds(NativeBondSnapshot? bonds, string partner)
    {
        if (bonds == null) return "unavailable";
        var parts = new List<string>(3);
        if (bonds.Sworn != null && bonds.Sworn.Contains(partner)) parts.Add("SWORN_BOND");
        if (bonds.Romance != null && bonds.Romance.TryGetValue(partner, out var rom)) parts.Add(rom.ToString());
        if (bonds.Spouse != null && bonds.Spouse.Contains(partner)) parts.Add("SPOUSE");
        return parts.Count == 0 ? "absent" : string.Join("|", parts);
    }

    private static string FormatAllBonds(NativeBondSnapshot? bonds)
    {
        if (bonds == null) return "unavailable";
        var sworn = bonds.Sworn == null ? "null" : Format(bonds.Sworn);
        var romance = bonds.Romance == null ? "null" : Format(bonds.Romance.Select(p => $"{p.Key}:{p.Value}"));
        var spouse = bonds.Spouse == null ? "null" : Format(bonds.Spouse);
        return $"sworn={sworn},romance={romance},spouse={spouse}";
    }

    private static void RecordCollections(RosterTrace target, string prefix, object? source, PropertyInfo[] properties)
    {
        foreach (var property in properties)
        {
            var value = source == null ? "unavailable" : Probe(() => Contents(property.GetValue(source)));
            target.Record($"{prefix}/{property.Name}", value);
        }
    }

    private static string Format(IEnumerable<string> entries) =>
        "[" + string.Join(",", entries.OrderBy(x => x, StringComparer.Ordinal)) + "]";

    // Enumerate actual members, including explicit zeroes and duplicate list entries.
    private static string Contents(object? collection)
    {
        if (collection == null)
            return "unavailable";
        var items = new List<string>();
        switch (collection)
        {
            case NativeDict dict:
                foreach (var pair in dict)
                    items.Add($"{pair.Key}:{pair.Value}");
                break;
            case NativeList list:
                for (int i = 0, count = list.Count; i < count; i++)
                    items.Add(list[i] ?? "<null>");
                break;
            case NativeBondList bonds:
                for (int i = 0, count = bonds.Count; i < count; i++)
                    items.Add(bonds[i] is { } e ? $"{e.PartnerId()}:{e.Score()}" : "<null>");
                break;
            default: return "unsupported";
        }
        return Format(items);
    }

    private static readonly Lazy<PropertyInfo[]> StateCollections = new(() =>
        typeof(BondState).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 &&
                (p.PropertyType == typeof(NativeDict) || p.PropertyType == typeof(NativeList)))
            .OrderBy(p => p.Name, StringComparer.Ordinal).ToArray());

    private static readonly Lazy<PropertyInfo[]> HeroCollections = new(() =>
        typeof(HeroRecord).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && p.PropertyType == typeof(NativeBondList))
            .OrderBy(p => p.Name, StringComparer.Ordinal).ToArray());

    private static string Describe(HeroRecord hero, string partner)
    {
        var state = hero.State();
        var parts = new List<string>
        {
            "level=" + Probe(() => Entry(state?.RelationLevels(), partner)),
            "sworn=" + Probe(() => Entry(state?.SwornBonds(), partner)),
            "spouse=" + Probe(() => Entry(state?.SpouseBonds(), partner)),
            "spouseList=" + Probe(() => Entry(state?.SpouseList(), partner)),
            "state=" + Probe(() => DescribeCollections(state, StateCollections.Value, partner)),
            "hero=" + Probe(() => DescribeCollections(hero, HeroCollections.Value, partner)),
        };
        return string.Join(" ", parts);
    }

    private static string DescribeCollections(object? source, PropertyInfo[] properties, string partner)
    {
        if (source == null)
            return "unavailable";
        var parts = new List<string>();
        var read = 0;
        foreach (var property in properties)
        {
            var result = Probe(() =>
            {
                var collection = property.GetValue(source);
                var hit = Entry(collection, partner);
                if (collection != null)
                    read++;
                return hit;
            });
            parts.Add($"{property.Name}={result}");
        }
        return $"{read}/{properties.Length}[{string.Join(",", parts)}]";
    }

    private static string Entry(object? collection, string partner)
    {
        switch (collection)
        {
            case null: return "unavailable";
            case NativeDict dict: return dict.TryGetValue(partner, out var score) ? score.ToString() : "absent";
            case NativeList list: return list.Contains(partner) ? "present" : "absent";
            case NativeBondList entries:
                for (var i = 0; i < entries.Count; i++)
                    if (entries[i] is { } entry && entry.PartnerId() == partner)
                        return entry.Score().ToString();
                return "absent";
            default: return "unsupported";
        }
    }
}
