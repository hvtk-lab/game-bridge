using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop.World;

using HeroRecord = COAEICEFHJA;
using NativeRelationKind = NOEGKGAGHIA;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class SwornBondSaveInterop
{
    private sealed record LoadedPair(string PlayerId, string PartnerId);

    private static ManualLogSource? log;
    private static Dictionary<string, Dictionary<string, int>>? records;
    private static bool loadSucceeded;
    private static readonly List<LoadedPair> restoredPairs = new();

    public static void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        try
        {
            var read = NativeSaveBindings.ReadHero.Resolve();
            var load = NativeSaveBindings.LoadSlot.Resolve();
            if (read == null || load == null)
                throw new MissingMethodException("Native save readers for sworn bonds");

            harmony.Patch(read, postfix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(HeroRead)));
            harmony.Patch(load, prefix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(BeginLoad)));

            var relations = NativeSaveBindings.BuildHeroRelations.Resolve();
            if (relations != null)
                harmony.Patch(relations, postfix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(RelationsBuilt)));
            var lookup = NativeSaveBindings.LookUpHeroRelation.Resolve();
            if (lookup != null)
                harmony.Patch(lookup, postfix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(RelationLookup)));
            logger.LogInfo("Sworn bond save reader and reload verification installed.");
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Sworn bond save verification unavailable: {ex.Message}");
        }
    }

    private static void BeginLoad(int __0)
    {
        Reset();
        records = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        log?.LogInfo($"Sworn bond save read started for slot {__0}.");
    }

    private static void HeroRead(HeroRecord __instance)
    {
        var heroId = __instance.NativeId();
        if (records == null || loadSucceeded || string.IsNullOrEmpty(heroId) ||
            __instance.State()?.SwornBonds() is not { Count: > 0 } bonds)
            return;
        var entries = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in bonds)
            entries[entry.Key] = entry.Value;
        records[heroId] = entries;
#if HVTK_ROSTER_TRACE
        log?.LogInfo($"Sworn bond deserialized {heroId}: stage={StageOf(__instance)}, entries={entries.Count}.");
#endif
    }

    public static void FinishLoad(bool success)
    {
        if (success)
        {
            loadSucceeded = true;
            SweepStaleBonds();
        }
        else
            Reset();
    }

    // Load-time auto-correction for stale saves, no command round-trip:
    // (a) sworn entries beside a spouse/lover bond are removed (priority
    // Spouse > Lover > Sworn, including native-invite-created pairs that
    // were never tracked); (b) level entries on NPC<->NPC sworn or
    // spouse/lover pairs are removed (they render as a duplicate Friend /
    // Good Friend / Best Friend row beside the bond card). Runs once per
    // successful load, idempotent.
    private static void SweepStaleBonds()
    {
        var clearedSworn = 0;
        var clearedLevels = 0;
        var cleared = new List<string>();
        try
        {
            // World roster, not the menu roster: EJOKPGMDLAF is still null
            // at load time (UI not built yet), DBFAOPOHEEP is ready.
            var ids = WorldInterop.RosterIds();
            if (ids.Count == 0)
            {
                log?.LogInfo("Sworn bond sweep: world roster empty, skipped.");
                return;
            }
            var playerId = WorldInterop.Player?.Id;
            foreach (var heroId in ids)
            {
                var state = WorldInterop.FindHero(heroId)?.State();
                if (state == null)
                    continue;
                var sworn = state.SwornBonds();
                var spouses = state.SpouseBonds();
                var levels = state.RelationLevels();
                var staleSworn = new List<string>();
                var staleLevels = new HashSet<string>(StringComparer.Ordinal);
                if (sworn is { Count: > 0 })
                {
                    foreach (var bond in sworn)
                    {
                        var otherId = bond.Key;
                        // Independent checks: a stale pair can carry both a
                        // spouse-conflicting sworn entry and a duplicate-causing
                        // level entry; clear each on its own merits.
                        if (spouses?.ContainsKey(otherId) == true)
                            staleSworn.Add(otherId);
                        if (playerId != null && heroId != playerId && otherId != playerId &&
                            levels?.ContainsKey(otherId) == true)
                            staleLevels.Add(otherId);
                    }
                }
                if (spouses is { Count: > 0 } && levels is { Count: > 0 } &&
                    playerId != null && heroId != playerId)
                {
                    foreach (var bond in spouses)
                    {
                        var otherId = bond.Key;
                        if (otherId != playerId && levels.ContainsKey(otherId))
                            staleLevels.Add(otherId);
                    }
                }
                foreach (var otherId in staleSworn)
                    try { sworn!.Remove(otherId); clearedSworn++; cleared.Add($"{heroId}->{otherId}:sworn"); } catch (Exception) { }
                foreach (var otherId in staleLevels)
                    try { levels!.Remove(otherId); clearedLevels++; cleared.Add($"{heroId}->{otherId}:level"); } catch (Exception) { }
            }
            log?.LogInfo($"Sworn bond sweep: roster={ids.Count}, player={playerId ?? "<none>"}, clearedSworn={clearedSworn}, clearedLevels={clearedLevels}, cleared=[{string.Join(", ", cleared.Take(24))}].");
        }
        catch (Exception ex)
        {
            log?.LogInfo($"Sworn bond sweep failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public static void RestoreLoadedPairs(HeroRecord player)
    {
        if (!loadSucceeded || records is not { } saved)
            return;
        records = null;
        loadSucceeded = false;
        var playerId = player.NativeId();
        SweepStaleBonds();
        if (!saved.TryGetValue(playerId, out var partners) ||
            player.State()?.SwornBonds() is not { } playerBonds)
        {
            log?.LogInfo($"Sworn bond reload {playerId}: deserialized records={saved.Count}, player entries={partners?.Count ?? 0}.");
            return;
        }

        var rosterPlayerBonds = WorldInterop.FindHero(playerId)?.State()?.SwornBonds();
        foreach (var (partnerId, playerValue) in partners)
        {
            if (!saved.TryGetValue(partnerId, out var reverse) || !reverse.TryGetValue(playerId, out var partnerValue) ||
                WorldInterop.FindHero(partnerId) is not { } partner ||
                partner.State()?.SwornBonds() is null || IsSpouseOrLover(player, partner))
                continue;

            var stageBefore = StageOf(partner);
            var partnerBonds = partner.State().SwornBonds();
            var playerHadBond = playerBonds.ContainsKey(partnerId);
            var partnerHadBond = partnerBonds.ContainsKey(playerId);
            if (!playerHadBond)
                playerBonds.Add(partnerId, playerValue);
            if (!partnerHadBond)
                partnerBonds.Add(playerId, partnerValue);
            if (rosterPlayerBonds != null && !rosterPlayerBonds.ContainsKey(partnerId))
                rosterPlayerBonds.Add(partnerId, playerValue);
            var playerLevelBefore = LevelOf(player, partnerId);
            var partnerLevelBefore = LevelOf(partner, playerId);
            var menuRoster = NativeWorldBindings.MenuRoster;
            var menuPlayer = menuRoster != null && menuRoster.TryGetValue(playerId, out var foundPlayer) ? foundPlayer : null;
            var menuPartner = menuRoster != null && menuRoster.TryGetValue(partnerId, out var foundPartner) ? foundPartner : null;
            var menuPlayerLevelBefore = menuPlayer != null ? LevelOf(menuPlayer, partnerId) : null;
            var menuPartnerLevelBefore = menuPartner != null ? LevelOf(menuPartner, playerId) : null;
            restoredPairs.Add(new LoadedPair(playerId, partnerId));
            int score = 0;
            var playerRelation = player.RelationKind(partnerId, ref score);
            var partnerRelation = partner.RelationKind(playerId, ref score);
            log?.LogInfo($"Sworn bond reload {playerId}<->{partnerId}: save={playerValue}/{partnerValue} stage={stageBefore}->{StageOf(partner)}, " +
                $"world before repair={playerHadBond}/{partnerHadBond}, native lookup={playerRelation}/{partnerRelation}, " +
                $"level world {FormatLevel(playerLevelBefore)}->{FormatLevel(LevelOf(player, partnerId))}/{FormatLevel(partnerLevelBefore)}->{FormatLevel(LevelOf(partner, playerId))}, " +
                $"level menu {FormatLevel(menuPlayerLevelBefore)}/{FormatLevel(menuPartnerLevelBefore)}.");
        }
    }

    private static string StageOf(HeroRecord hero)
    {
        try { return hero.RelationStageCode().ToString(); }
        catch (Exception) { return "<unavailable>"; }
    }

    private static int? LevelOf(HeroRecord hero, string otherId) =>
        hero.State()?.RelationLevels()?.TryGetValue(otherId, out var level) == true ? level : null;

    private static string FormatLevel(int? level) => level?.ToString() ?? "<none>";

    private static bool IsSpouseOrLover(HeroRecord first, HeroRecord second) =>
        first.State()?.SpouseBonds()?.ContainsKey(second.NativeId()) == true ||
        second.State()?.SpouseBonds()?.ContainsKey(first.NativeId()) == true;

    private static string BondValueOf(HeroRecord? hero, string otherId) =>
        hero?.State()?.SwornBonds()?.TryGetValue(otherId, out var value) == true ? value.ToString() : "<none>";

    public static void TrackPair(string firstId, string secondId)
    {
        if (restoredPairs.Any(pair =>
                (pair.PlayerId == firstId && pair.PartnerId == secondId) ||
                (pair.PlayerId == secondId && pair.PartnerId == firstId)))
            return;
        restoredPairs.Add(new LoadedPair(firstId, secondId));
    }

    private static bool IsTracked(string firstId, string secondId) =>
        restoredPairs.Any(pair =>
            (pair.PlayerId == firstId && pair.PartnerId == secondId) ||
            (pair.PlayerId == secondId && pair.PartnerId == firstId));

    // Lookup and panel postfixes must never repair or advance a relationship.
    private static void RelationLookup(HeroRecord __instance, string __0, ref int __1, ref NativeRelationKind __result)
    {
        var selfId = __instance.NativeId();
        if (!IsTracked(selfId, __0))
            return;
        var favor = 0;
        try { favor = __instance.Favor(__0); } catch (Exception) { }
        var dictValue = __instance.State()?.SwornBonds()?.TryGetValue(__0, out var v) == true ? v : -1;
        var caller = "";
        try
        {
            var frames = new System.Diagnostics.StackTrace(1).GetFrames();
            if (frames != null)
                foreach (var frame in frames.Take(6))
                {
                    var method = frame.GetMethod();
                    if (method?.DeclaringType != null)
                        caller += method.DeclaringType.Name + "." + method.Name + " <- ";
                }
        }
        catch (Exception) { }
        log?.LogInfo($"Sworn bond lookup {selfId}->{__0}: result={__result} score={__1} favor={favor} dict={dictValue} caller={caller}");
    }

    private static void RelationsBuilt()
    {
        if (restoredPairs.Count == 0 || UI_HeroInfoUI.m_curHero is not { } hero)
            return;
        var heroId = hero.NativeId();
        foreach (var pair in restoredPairs)
        {
            if (heroId != pair.PlayerId && heroId != pair.PartnerId)
                continue;
            var other = heroId == pair.PlayerId ? pair.PartnerId : pair.PlayerId;
            var menuRoster = NativeWorldBindings.MenuRoster;
            var candidate = menuRoster != null && menuRoster.TryGetValue(other, out var found) ? found : null;
            var relations = UI_HeroInfoUI.m_listRelationHero;
            var labels = UI_HeroInfoUI.m_listRelationHeroStr;
            var displayCount = relations?.Count ?? 0;
            var shown = new List<string>();
            for (var index = 0; index < displayCount; index++)
                if (relations![index]?.NativeId() == other)
                    shown.Add(labels != null && index < labels.Count ? labels[index] : "<unlabeled>");
            var candidateScore = 0;
            var candidateLookup = candidate?.RelationKind(heroId, ref candidateScore);
            log?.LogInfo($"Sworn bond native profile {heroId}->{other}: " +
                $"key={hero.State()?.SwornBonds()?.ContainsKey(other) == true}, " +
                $"target status={candidate?.State()?.StatusName() ?? "<missing>"}, " +
                $"candidateKey={candidate?.State()?.SwornBonds()?.ContainsKey(heroId) == true}, " +
                $"candidateLookup={candidateLookup?.ToString() ?? "<missing>"}/{candidateScore}, " +
                $"sameInstance={ReferenceEquals(hero, candidate)}, relation rows=[{string.Join(", ", shown)}], " +
                $"menuBond={BondValueOf(hero, other)}/{BondValueOf(candidate, heroId)}, " +
                $"menuLevel={FormatLevel(LevelOf(hero, other))}/{FormatLevel(candidate != null ? LevelOf(candidate, heroId) : null)}.");
        }
    }

    public static void Reset()
    {
        records = null;
        loadSucceeded = false;
        restoredPairs.Clear();
    }
}
