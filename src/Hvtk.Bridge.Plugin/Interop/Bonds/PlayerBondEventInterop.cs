using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.World;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerBondEventInterop
{
    // Readable aliases for obfuscated game statics (verified via ilspycmd on interop Assembly-CSharp).
    private static WorldSceneCtrl? WorldMapScene => JCCFMNEPIHL.OPNGLDBBCHO;
    private static bool VanillaEventRunning => PHGCCAEHCHB.AABCMOBBGAL;
    private static int VanillaEventQueueCount => PHGCCAEHCHB.EDAMAMOHNIH?.Count ?? 0;

    // WorldSceneCtrl is assigned in Awake and never cleared (Cpp2IL), so it must not gate triggering.
    // Vanilla GlobalUpdateCtrl.Update only checks the running flag + event queue before dispatching.
    public static bool CanTrigger() =>
        WorldInterop.CanShowSocialUi()
        && !VanillaEventRunning
        && VanillaEventQueueCount == 0;

    private static string DescribeGates()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var map = WorldMapScene;
        return $"activeScene={scene}, socialUiReady={WorldInterop.CanShowSocialUi()}, " +
               $"onWorldMap={map != null} (activeAndEnabled={map?.isActiveAndEnabled}), " +
               $"vanillaEventRunning={VanillaEventRunning}, vanillaEventQueue={VanillaEventQueueCount}";
    }

    public static bool TryTrigger(
        string npcId,
        HeroRelationType relationType,
        bool npcHasSpouse,
        bool skipWeddingCeremony,
        Action<string>? log = null)
    {
        var eventIds = PlayerBondEventCatalog.SelectEventIds(relationType, npcHasSpouse, skipWeddingCeremony);
        if (eventIds.Count == 0)
            return true;

        if (!CanTrigger())
        {
            log?.Invoke(
                $"PlayerBondEventInterop.TryTrigger({npcId}, {relationType}) blocked: {DescribeGates()}");
            return false;
        }

        var table = OOAOLFDEOIM.MKFFCDOAEEK;
        if (table == null)
        {
            log?.Invoke($"PlayerBondEventInterop.TryTrigger({npcId}, {relationType}) deferred: event table unavailable.");
            return false;
        }

        var events = new List<KGBFGEDMIEI>(eventIds.Count);
        foreach (var id in eventIds)
        {
            if (!table.TryGetValue(id, out var ev) || ev == null)
                throw new InvalidOperationException($"Vanilla bond GameEvent '{id}' was not found in game data.");
            events.Add(ev);
        }

        PHGCCAEHCHB.EDAMAMOHNIH ??= new Il2CppSystem.Collections.Generic.Queue<KGBFGEDMIEI>();
        PHGCCAEHCHB.DLINFOHJKMH = npcId;
        foreach (var ev in events)
        {
            ev.HEAHBKAPAJH = ICOAFCDEMMP.Other;
            ev.AJHILBJPAIA = npcId;
            ev.LHKOCBLEJHK = false;
            PHGCCAEHCHB.EDAMAMOHNIH.Enqueue(ev);
        }

        log?.Invoke(
            $"PlayerBondEventInterop: triggered {relationType} for {npcId} " +
            $"(npcHasSpouse={npcHasSpouse}, skipWeddingCeremony={skipWeddingCeremony}, events=[{string.Join(", ", eventIds)}]).");
        return true;
    }
}
