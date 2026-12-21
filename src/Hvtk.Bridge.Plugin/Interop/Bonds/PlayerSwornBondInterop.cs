using BepInEx.Logging;
using HarmonyLib;
using NativeHeroIds = Il2CppSystem.Collections.Generic.List<string>;
using Hvtk.Bridge.Game.Interop.World;

using GameEventDispatcher = PHGCCAEHCHB;
using NativeGameEvent = KGBFGEDMIEI;
using GameEventKind = ICOAFCDEMMP;
using HeroRecord = COAEICEFHJA;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerSwornBondInterop
{
    private sealed class Ceremony
    {
        public Ceremony(string commandId, string npcId)
        {
            CommandId = commandId;
            NpcId = npcId;
        }

        public string CommandId { get; }
        public string NpcId { get; }
        public bool Dispatched { get; set; }
        public string? ResolvedNpcId { get; set; }
        public string? UnexpectedNpcId { get; set; }
    }

    private static Ceremony? pending;
    private static ManualLogSource? log;
    private static bool hooksReady;

    public static void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        try
        {
            Patch(typeof(GameEventDispatcher), nameof(GameEventDispatcher.GINGEDNDBLF),
                new[] { typeof(NativeGameEvent) }, nameof(Dispatching), prefix: true);
            Patch(typeof(GPMDEKDINCE), nameof(GPMDEKDINCE.LCBAGHMAJOM),
                new[] { typeof(GPMDEKDINCE), typeof(bool) }, nameof(BindParticipant), prefix: true);
            Patch(typeof(ConversationCtrl), nameof(ConversationCtrl.PKPDJBHGFGM),
                new[] { typeof(bool) }, nameof(Resolved));
            hooksReady = true;
            logger.LogInfo("Player sworn bond ceremony hooks installed.");
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Player sworn bond ceremony hooks unavailable: {ex.Message}");
        }

        void Patch(Type type, string method, Type[] arguments, string callback, bool prefix = false)
        {
            var original = AccessTools.Method(type, method, arguments)
                ?? throw new MissingMethodException(type.Name, method);
            var hook = new HarmonyMethod(typeof(PlayerSwornBondInterop), callback);
            harmony.Patch(original, prefix: prefix ? hook : null, postfix: prefix ? null : hook);
        }
    }

    public static bool Apply(string commandId, string npcId, Func<bool> start, Func<bool> isPersisted, Func<bool> persist)
    {
        if (pending is { } ceremony)
        {
            // Vanilla can leave the ceremony without calling CloseCurUI on its original controller.
            // After resolving the oath speaker, wait for dialogue and the vanilla event queue to settle.
            if (ceremony.CommandId != commandId || !PlayerBondEventInterop.CanTrigger())
                return false;

            pending = null;
            if (ceremony.UnexpectedNpcId != null || ceremony.ResolvedNpcId != npcId)
                throw new InvalidOperationException($"Sworn ceremony settled without verifying participant {npcId}; resolved {ceremony.UnexpectedNpcId ?? ceremony.ResolvedNpcId ?? "<none>"}.");
            if (!persist() || !isPersisted())
                throw new InvalidOperationException($"Native sworn bond for {npcId} could not be verified.");
            log?.LogInfo($"Sworn ceremony completed with {npcId}. Native bond verified for command {commandId}.");
            return true;
        }

        if (isPersisted())
        {
            if (!persist())
                throw new InvalidOperationException($"Native sworn bond for {npcId} could not be normalized.");
            log?.LogInfo($"Native bond already verified for {npcId}; completing pending command {commandId}.");
            return true;
        }
        if (!hooksReady)
            throw new InvalidOperationException("Player sworn bond ceremony hooks are unavailable.");
        if (start())
            pending = new Ceremony(commandId, npcId);
        return false;
    }

    public static void Reset() => pending = null;

    private static void Dispatching(NativeGameEvent __0)
    {
        if (pending is { } ceremony && __0.GNBJMIDPNMF == PlayerBondEventCatalog.SwornCeremonyEventId &&
            __0.HEAHBKAPAJH == GameEventKind.Mission && __0.AJHILBJPAIA == PlayerBondEventCatalog.SwornCeremonyMissionId)
            ceremony.Dispatched = true;
    }

    private static void BindParticipant(GPMDEKDINCE __0)
    {
        if (pending is not { Dispatched: true } ceremony ||
            __0.LOCMDHBKDNG != GameEventKind.Mission || __0.AJHILBJPAIA != PlayerBondEventCatalog.SwornCeremonyMissionId)
            return;

        var ids = __0.DLMCNMFMEKC;
        if (ids != null && ids.Count > 0 && ids[0] == ceremony.NpcId)
            return;

        // The ceremony resolves npcID=3, speakerIndex=0 from this list before using mission fallback.
        // Assign a conversation-local list so a shared mission participant list is never edited.
        var participants = new NativeHeroIds();
        participants.Add(ceremony.NpcId);
        if (ids != null)
            for (var index = 1; index < ids.Count; index++)
                participants.Add(ids[index]);
        __0.DLMCNMFMEKC = participants;
        log?.LogInfo($"Sworn ceremony bound participant 0 to {ceremony.NpcId}.");
    }

    private static void Resolved(ConversationCtrl __instance, HeroRecord? __result)
    {
        if (pending is not { Dispatched: true } ceremony ||
            __instance.m_conversationID != PlayerBondEventCatalog.SwornCeremonyConversationId ||
            __instance.JPCDDKBJJPB is not { NNGAAODNMHN: 3, JNBPJIFKOCO: 0 })
            return;

        var actual = __result?.NativeId();
        if (actual == null)
            return;
        if (actual != ceremony.NpcId)
            ceremony.UnexpectedNpcId ??= actual;
        if (ceremony.ResolvedNpcId == actual)
            return;
        ceremony.ResolvedNpcId = actual;
        log?.LogInfo($"Sworn ceremony resolved participant 0 to {actual} (expected {ceremony.NpcId}).");
    }
}
