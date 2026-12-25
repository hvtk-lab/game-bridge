using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.World;

using static Hvtk.Bridge.Game.Interop.Bonds.NativeBondEventBindings;
using NativeGameEvent = KGBFGEDMIEI;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerBondEventInterop
{
    // WorldSceneCtrl is assigned in Awake and never cleared (Cpp2IL), so it must not gate triggering.
    // Vanilla GlobalUpdateCtrl.Update only checks the running flag + event queue before dispatching.
    public static bool CanTrigger() =>
        WorldInterop.CanShowSocialUi()
        && !NoUIConversationCtrl.m_isOpen
        && !VanillaEventRunning
        && VanillaEventQueueCount == 0;

    // Dialogue/ceremony outcomes (e.g. RelationUp 1903005, confession, wedding) run on the
    // interaction event queue, so settlement checks must wait for both queues to drain.
    public static bool CanSettle() =>
        CanTrigger()
        && !InteractionEventRunning
        && InteractionEventQueueCount == 0;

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

        var table = EventTable;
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

        PrepareVanillaQueue(npcId);
        foreach (var ev in events)
            ev.EnqueueVanillaEvent(npcId);

        log?.Invoke(
            $"PlayerBondEventInterop: triggered {relationType} for {npcId} " +
            $"(npcHasSpouse={npcHasSpouse}, events=[{string.Join(", ", eventIds)}]).");
        return true;
    }
}
