using BepInEx.Logging;
using HarmonyLib;
using System.Reflection;
using Hvtk.Bridge.Game.Interop.World;

using HeroRecord = COAEICEFHJA;
using NativeRelationKind = NOEGKGAGHIA;
using SaveLoadController = PFGMMOAKHML;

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
            var read = AccessTools.Method(typeof(HeroRecord), nameof(HeroRecord.DEACJDKOLPL),
                new[] { typeof(Il2CppSystem.IO.BinaryReader), typeof(int) });
            var load = AccessTools.Method(typeof(SaveLoadController), nameof(SaveLoadController.EEHOLPAEBDE), new[] { typeof(int) });
            if (read == null || load == null)
                throw new MissingMethodException("Native save readers for sworn bonds");

            harmony.Patch(read, postfix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(HeroRead)));
            harmony.Patch(load, prefix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(BeginLoad)));

            var relations = AccessTools.Method(typeof(UI_HeroInfoUI), nameof(UI_HeroInfoUI.BBHFPHBFBMO), Type.EmptyTypes);
            if (relations != null)
                harmony.Patch(relations, postfix: new HarmonyMethod(typeof(SwornBondSaveInterop), nameof(RelationsBuilt)));
            var lookup = AccessTools.Method(typeof(HeroRecord), nameof(HeroRecord.AEGOGDEFHJD),
                new[] { typeof(string), typeof(int).MakeByRefType() });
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
            __instance.State()?.CBNFNNLDMML is not { Count: > 0 } bonds)
            return;
        var entries = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in bonds)
            entries[entry.Key] = entry.Value;
        records[heroId] = entries;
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
    // were never tracked); (b) level entries on NPC<->NPC sworn pairs are
    // removed (they render as a duplicate Best Friend row; native sworn
    // pairs carry none). Runs once per successful load, idempotent.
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
                var sworn = state?.CBNFNNLDMML;
                if (sworn == null || sworn.Count == 0)
                    continue;
                var staleSworn = new List<string>();
                var staleLevels = new List<string>();
                var st = state!;
                foreach (var bond in sworn)
                {
                    var otherId = bond.Key;
                    // Independent checks: a stale pair can carry both a
                    // spouse-conflicting sworn entry and a duplicate-causing
                    // level entry; clear each on its own merits.
                    if (st.MMLDBKMOPMP?.ContainsKey(otherId) == true)
                        staleSworn.Add(otherId);
                    if (playerId != null && heroId != playerId && otherId != playerId &&
                        st.CDGIJNJECOF?.ContainsKey(otherId) == true)
                        staleLevels.Add(otherId);
                }
                foreach (var otherId in staleSworn)
                    try { sworn.Remove(otherId); clearedSworn++; cleared.Add($"{heroId}->{otherId}:sworn"); } catch (Exception) { }
                foreach (var otherId in staleLevels)
                    try { st.CDGIJNJECOF?.Remove(otherId); clearedLevels++; cleared.Add($"{heroId}->{otherId}:level"); } catch (Exception) { }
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
            player.State()?.CBNFNNLDMML is not { } playerBonds)
        {
            log?.LogInfo($"Sworn bond reload {playerId}: deserialized records={saved.Count}, player entries={partners?.Count ?? 0}.");
            return;
        }

        var rosterPlayerBonds = WorldInterop.FindHero(playerId)?.State()?.CBNFNNLDMML;
        foreach (var (partnerId, playerValue) in partners)
        {
            if (!saved.TryGetValue(partnerId, out var reverse) || !reverse.TryGetValue(playerId, out var partnerValue) ||
                WorldInterop.FindHero(partnerId) is not { AMPFPDCFKML.CBNFNNLDMML: { } } partner)
                continue;

            var partnerBonds = partner.State().CBNFNNLDMML;
            var playerHadBond = playerBonds.ContainsKey(partnerId);
            var partnerHadBond = partnerBonds.ContainsKey(playerId);
            if (!playerHadBond)
                playerBonds.Add(partnerId, playerValue);
            if (!partnerHadBond)
                partnerBonds.Add(playerId, partnerValue);
            if (rosterPlayerBonds != null && !rosterPlayerBonds.ContainsKey(partnerId))
                rosterPlayerBonds.Add(partnerId, playerValue);
            var bondedValue = Math.Max(playerValue, partnerValue);
            playerBonds[partnerId] = bondedValue;
            partnerBonds[playerId] = bondedValue;
            if (rosterPlayerBonds != null)
                rosterPlayerBonds[partnerId] = bondedValue;

            var playerLevelBefore = LevelOf(player, partnerId);
            var partnerLevelBefore = LevelOf(partner, playerId);
            var menuRoster = UI_HeroInfoUI.EJOKPGMDLAF;
            var menuPlayer = menuRoster != null && menuRoster.TryGetValue(playerId, out var foundPlayer) ? foundPlayer : null;
            var menuPartner = menuRoster != null && menuRoster.TryGetValue(partnerId, out var foundPartner) ? foundPartner : null;
            var menuPlayerLevelBefore = menuPlayer != null ? LevelOf(menuPlayer, partnerId) : null;
            var menuPartnerLevelBefore = menuPartner != null ? LevelOf(menuPartner, playerId) : null;
            PromoteLevel(player, partnerId);
            PromoteLevel(partner, playerId);
            if (menuPlayer != null)
                PromoteLevel(menuPlayer, partnerId);
            if (menuPartner != null)
                PromoteLevel(menuPartner, playerId);
            BondInterop.SetBrotherCategory(partner);
            if (menuPartner != null)
                BondInterop.SetBrotherCategory(menuPartner);

            restoredPairs.Add(new LoadedPair(playerId, partnerId));
            int score = 0;
            var playerRelation = player.RelationKind(partnerId, ref score);
            var partnerRelation = partner.RelationKind(playerId, ref score);
            log?.LogInfo($"Sworn bond reload {playerId}<->{partnerId}: save={playerValue}/{partnerValue} bonded={bondedValue}, " +
                $"world before repair={playerHadBond}/{partnerHadBond}, native lookup={playerRelation}/{partnerRelation}, " +
                $"level world {FormatLevel(playerLevelBefore)}->{FormatLevel(LevelOf(player, partnerId))}/{FormatLevel(partnerLevelBefore)}->{FormatLevel(LevelOf(partner, playerId))}, " +
                $"level menu {FormatLevel(menuPlayerLevelBefore)}/{FormatLevel(menuPartnerLevelBefore)}.");
        }
    }

    private static int? LevelOf(HeroRecord hero, string otherId) =>
        hero.State()?.CDGIJNJECOF?.TryGetValue(otherId, out var level) == true ? level : null;

    private static void PromoteLevel(HeroRecord hero, string otherId)
    {
        var levels = hero.State()?.CDGIJNJECOF;
        if (levels == null)
            return;
        if (!levels.TryGetValue(otherId, out var level) || level < 5)
            levels[otherId] = 5;
    }

    private static string FormatLevel(int? level) => level?.ToString() ?? "<none>";

    // Level promotion is player-path only: a level-5 entry between two NPCs
    // makes the native panel render the partner a second time (Best Friend
    // beside Sworn Bond). NPC pairs get any stale entry cleared instead.
    private static bool InvolvesPlayer(string firstId, string secondId)
    {
        var playerId = WorldInterop.Player?.Id;
        return playerId != null && (firstId == playerId || secondId == playerId);
    }

    private static void ClearLevel(HeroRecord hero, string otherId)
    {
        try { hero.State()?.CDGIJNJECOF?.Remove(otherId); }
        catch (Exception) { }
    }

    // Auto-correction for stale saves: native invite events can create a
    // sworn entry beside an existing spouse/lover bond (the PR #50 hole —
    // command guards never see native events). Whenever the bridge
    // observes such a pair at panel-build or lookup time, the stale sworn
    // entries are cleared without needing a command.
    private static bool IsSpouseOrLover(HeroRecord first, HeroRecord second) =>
        first.State()?.MMLDBKMOPMP?.ContainsKey(second.NativeId()) == true ||
        second.State()?.MMLDBKMOPMP?.ContainsKey(first.NativeId()) == true;

    private static void ClearSwornEntries(HeroRecord first, HeroRecord second)
    {
        try { first.State()?.CBNFNNLDMML?.Remove(second.NativeId()); }
        catch (Exception) { }
        try { second.State()?.CBNFNNLDMML?.Remove(first.NativeId()); }
        catch (Exception) { }
    }

    private static string BondValueOf(HeroRecord? hero, string otherId) =>
        hero?.State()?.CBNFNNLDMML?.TryGetValue(otherId, out var value) == true ? value.ToString() : "<none>";

    private static void NormalizeBond(HeroRecord first, HeroRecord second)
    {
        var firstBonds = first.State()?.CBNFNNLDMML;
        var secondBonds = second.State()?.CBNFNNLDMML;
        if (firstBonds == null || secondBonds == null ||
            !firstBonds.TryGetValue(second.NativeId(), out var firstValue) ||
            !secondBonds.TryGetValue(first.NativeId(), out var secondValue))
            return;
        var bonded = Math.Max(firstValue, secondValue);
        firstBonds[second.NativeId()] = bonded;
        secondBonds[first.NativeId()] = bonded;
        BondInterop.SetBrotherCategory(first);
        BondInterop.SetBrotherCategory(second);
    }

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

    private static HeroRecord? ResolvePartner(HeroRecord instance, string selfId, string otherId)
    {
        var menuRoster = UI_HeroInfoUI.EJOKPGMDLAF;
        if (menuRoster != null &&
            menuRoster.TryGetValue(selfId, out var selfMenu) && ReferenceEquals(selfMenu, instance) &&
            menuRoster.TryGetValue(otherId, out var partnerMenu))
            return partnerMenu;
        return WorldInterop.FindHero(otherId);
    }

    private static void RelationLookup(HeroRecord __instance, string __0, ref int __1, ref NativeRelationKind __result)
    {
        var selfId = __instance.NativeId();
        if (!IsTracked(selfId, __0))
            return;
        var partner = ResolvePartner(__instance, selfId, __0);
        if (partner != null)
        {
            if (IsSpouseOrLover(__instance, partner))
            {
                ClearSwornEntries(__instance, partner);
                return;
            }
            NormalizeBond(__instance, partner);
            if (InvolvesPlayer(selfId, __0))
            {
                PromoteLevel(__instance, __0);
                PromoteLevel(partner, selfId);
            }
            else
            {
                ClearLevel(__instance, __0);
                ClearLevel(partner, selfId);
            }
        }
        var favor = 0;
        try { favor = __instance.Favor(__0); } catch (Exception) { }
        var dictValue = __instance.State()?.CBNFNNLDMML?.TryGetValue(__0, out var v) == true ? v : -1;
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
            var menuRoster = UI_HeroInfoUI.EJOKPGMDLAF;
            var candidate = menuRoster != null && menuRoster.TryGetValue(other, out var found) ? found : null;
            if (candidate != null)
            {
                if (IsSpouseOrLover(hero, candidate))
                {
                    ClearSwornEntries(hero, candidate);
                }
                else
                {
                    NormalizeBond(hero, candidate);
                    if (InvolvesPlayer(heroId, other))
                    {
                        PromoteLevel(hero, other);
                        PromoteLevel(candidate, heroId);
                    }
                    else
                    {
                        ClearLevel(hero, other);
                        ClearLevel(candidate, heroId);
                    }
                }
            }
            var relations = UI_HeroInfoUI.m_listRelationHero;
            var labels = UI_HeroInfoUI.m_listRelationHeroStr;
            var displayCount = relations?.Count ?? 0;
            var shown = new List<string>();
            for (var index = 0; index < displayCount; index++)
                if (relations![index]?.GNBJMIDPNMF == other)
                    shown.Add(labels != null && index < labels.Count ? labels[index] : "<unlabeled>");
            var candidateScore = 0;
            var candidateLookup = candidate?.RelationKind(heroId, ref candidateScore);
            log?.LogInfo($"Sworn bond native profile {heroId}->{other}: " +
                $"key={hero.State()?.CBNFNNLDMML?.ContainsKey(other) == true}, " +
                $"target status={candidate?.State()?.PAEABACMIMN.ToString() ?? "<missing>"}, " +
                $"candidateKey={candidate?.State()?.CBNFNNLDMML?.ContainsKey(heroId) == true}, " +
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
