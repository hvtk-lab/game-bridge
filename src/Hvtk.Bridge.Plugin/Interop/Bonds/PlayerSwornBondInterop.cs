using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop.World;

using NativeConversation = GPMDEKDINCE;
using NativeEventAction = OBFFLBPEDED;
using NativeGameEvent = KGBFGEDMIEI;
using GameEventKind = ICOAFCDEMMP;
using HeroRecord = COAEICEFHJA;
using NativeParticipants = Il2CppSystem.Collections.Generic.List<string>;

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
            var callbacks = typeof(PlayerSwornBondInterop);
            NativeConversationBindings.DispatchSwornEvent.Patch(harmony, callbacks, prefix: nameof(Dispatching));
            NativeConversationBindings.ResolveConversationParticipants.Patch(harmony, callbacks, prefix: nameof(BindParticipant));
            NativeConversationBindings.ResolveConversationSpeaker.Patch(harmony, callbacks, postfix: nameof(Resolved));
            NativeConversationBindings.WriteInteractionRelation.Patch(harmony, callbacks, prefix: nameof(BindingRelationTarget));
            hooksReady = true;
            logger.LogInfo("Player sworn bond ceremony hooks installed.");
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Player sworn bond ceremony hooks unavailable: {ex.Message}");
        }
    }

    public static bool Apply(string commandId, string npcId, Func<bool> start, Func<bool> isPersisted, Func<bool> persist)
    {
        if (pending is { } ceremony)
        {
            // Vanilla can leave the ceremony without calling CloseCurUI on its original controller.
            // Wait for dialogue, the vanilla queue, and the interaction queue (RelationUp 1903005) to drain.
            if (ceremony.CommandId != commandId || !PlayerBondEventInterop.CanSettle())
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
        if (pending is { } ceremony && __0.EventId() == PlayerBondEventCatalog.SwornCeremonyEventId &&
            __0.SourceKind() == GameEventKind.Mission && __0.SourceId() == PlayerBondEventCatalog.SwornCeremonyMissionId)
            ceremony.Dispatched = true;
    }

    private static void BindParticipant(NativeConversation __0)
    {
        if (pending is not { Dispatched: true } ceremony ||
            __0.SourceKind() != GameEventKind.Mission || __0.SourceId() != PlayerBondEventCatalog.SwornCeremonyMissionId)
            return;

        var ids = __0.Participants();
        if (ids != null && ids.Count > 0 && ids[0] == ceremony.NpcId)
            return;

        // The ceremony resolves npcID=3, speakerIndex=0 from this list before using mission fallback.
        // Assign a conversation-local list so a shared mission participant list is never edited.
        var participants = new NativeParticipants();
        participants.Add(ceremony.NpcId);
        if (ids != null)
            for (var index = 1; index < ids.Count; index++)
                participants.Add(ids[index]);
        __0.SetParticipants(participants);
        log?.LogInfo($"Sworn ceremony bound participant 0 to {ceremony.NpcId}.");
    }

    private static void BindingRelationTarget(NativeGameEvent __0, ref string? __1)
    {
        if (pending is not { Dispatched: true } ceremony || __0 == null ||
            __0.ActionKind() != NativeEventAction.RelationUp)
            return;

        if (__0.SourceKind() == GameEventKind.Dialog && __0.SourceId() == PlayerBondEventCatalog.SwornCeremonyConversationId ||
            __0.SourceKind() == GameEventKind.Mission && __0.SourceId() == PlayerBondEventCatalog.SwornCeremonyMissionId)
        {
            var original = __1;
            if (original != ceremony.NpcId)
                __1 = ceremony.NpcId;
            log?.LogInfo($"Sworn ceremony RelationUp event={__0.EventId()} source={__0.SourceKind()}:{__0.SourceId()} target={original ?? "<null>"}->{__1}.");
        }
    }

    private static void Resolved(ConversationCtrl __instance, bool __0, ref HeroRecord? __result)
    {
        if (pending is not { Dispatched: true } ceremony ||
            __instance.m_conversationID != PlayerBondEventCatalog.SwornCeremonyConversationId ||
            __instance.CurrentLine() is not { } line || line.SpeakerIndex() != 0)
            return;

        var role = line.SpeakerRole();
        // The opening reply uses the interaction partner. The later vows use participant slot 0.
        if (!__0 && role == 1)
        {
            __result = WorldInterop.FindHero(ceremony.NpcId) ?? __result;
            return;
        }

        if (role != 3)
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
