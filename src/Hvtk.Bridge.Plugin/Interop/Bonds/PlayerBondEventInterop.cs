using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.World;

using GameEventDispatcher = PHGCCAEHCHB;
using NativeGameEvent = KGBFGEDMIEI;
using GameEventKind = ICOAFCDEMMP;
using GameDataTables = OOAOLFDEOIM;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerBondEventInterop
{
    // Readable aliases for obfuscated game statics (verified via ilspycmd on interop Assembly-CSharp).
    private static WorldSceneCtrl? WorldMapScene => JCCFMNEPIHL.OPNGLDBBCHO;
    private static bool VanillaEventRunning => GameEventDispatcher.AABCMOBBGAL;
    private static int VanillaEventQueueCount => GameEventDispatcher.EDAMAMOHNIH?.Count ?? 0;

    // WorldSceneCtrl is assigned in Awake and never cleared (Cpp2IL), so it must not gate triggering.
    // Vanilla GlobalUpdateCtrl.Update only checks the running flag + event queue before dispatching.
    public static bool CanTrigger() =>
        WorldInterop.CanShowSocialUi()
        && !NoUIConversationCtrl.m_isOpen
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
        Action<string>? log = null)
    {
        var eventIds = PlayerBondEventCatalog.SelectEventIds(relationType, npcHasSpouse);
        return EnqueueEvents(npcId, relationType, npcHasSpouse, eventIds, log);
    }

    private static bool EnqueueEvents(
        string npcId,
        HeroRelationType relationType,
        bool npcHasSpouse,
        IReadOnlyList<string> eventIds,
        Action<string>? log)
    {
        if (eventIds.Count == 0)
            return true;

        if (!CanTrigger())
        {
            log?.Invoke(
                $"PlayerBondEventInterop.TryTrigger({npcId}, {relationType}) blocked: {DescribeGates()}");
            return false;
        }

        var table = GameDataTables.MKFFCDOAEEK;
        if (table == null)
        {
            log?.Invoke($"PlayerBondEventInterop.TryTrigger({npcId}, {relationType}) deferred: event table unavailable.");
            return false;
        }

        var events = new List<NativeGameEvent>(eventIds.Count);
        foreach (var id in eventIds)
        {
            if (!table.TryGetValue(id, out var ev) || ev == null)
                throw new InvalidOperationException($"Vanilla bond GameEvent '{id}' was not found in game data.");
            events.Add(ev);
        }

        GameEventDispatcher.EDAMAMOHNIH ??= new Il2CppSystem.Collections.Generic.Queue<NativeGameEvent>();
        GameEventDispatcher.DLINFOHJKMH = npcId;
        foreach (var ev in events)
        {
            ev.HEAHBKAPAJH = GameEventKind.Other;
            ev.AJHILBJPAIA = npcId;
            ev.LHKOCBLEJHK = false;
            GameEventDispatcher.EDAMAMOHNIH.Enqueue(ev);
        }

        log?.Invoke(
            $"PlayerBondEventInterop: triggered {relationType} for {npcId} " +
            $"(npcHasSpouse={npcHasSpouse}, events=[{string.Join(", ", eventIds)}]).");
        return true;
    }
}
