using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.World;
using HeroRecord = COAEICEFHJA;
using NativeConversation = GPMDEKDINCE;
using NativeEventAction = OBFFLBPEDED;
using static Hvtk.Bridge.Game.Interop.Bonds.NativeBondEventBindings;
using NativeEventKind = ICOAFCDEMMP;
using NativeGameEvent = KGBFGEDMIEI;
using NativeOption = BGDONOEJHKH;
using NativeOptionTable = Il2CppSystem.Collections.Generic.Dictionary<string, BGDONOEJHKH>;
using NativeParticipants = Il2CppSystem.Collections.Generic.List<string>;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerRomanceBondInterop
{
    private const int WeddingTimeoutDays = 30;

    private sealed record Attempt(string OptionId, HeroRelationType Relation);

    private sealed record Ceremony(string CommandId, string NpcId, HeroRelationType Relation, int StartDay,
        NativeOptionTable Options, NativeOption Option)
    {
        public bool WeddingDispatched { get; set; }
        public NativeConversation? WeddingConversation { get; set; }
        public NativeParticipants? OriginalParticipants { get; set; }
        public NativeParticipants? BoundParticipants { get; set; }
    }

    private static Ceremony? pending;
    private static Attempt? active;
    private static bool hooksReady;

    public static void Install(Harmony harmony, ManualLogSource logger)
    {
        hooksReady = false;
        try
        {
            var callbacks = typeof(PlayerRomanceBondInterop);
            NativeConversationBindings.DispatchInteractionEvent.Patch(harmony, callbacks, prefix: nameof(Dispatching));
            NativeConversationBindings.WriteInteractionRelation.Patch(harmony, callbacks, prefix: nameof(WritingRelation));
            NativeConversationBindings.ResolveConversationParticipants.Patch(harmony, callbacks, postfix: nameof(ResolvedParticipants));
            NativeConversationBindings.ResolveConversationSpeaker.Patch(harmony, callbacks, postfix: nameof(ResolveOpeningReply));
            hooksReady = true;
        }
        catch (Exception ex)
        {
            hooksReady = false;
            logger.LogWarning($"Romance hook installation failed: {ex.Message}");
        }
    }

    public static bool Apply(string commandId, string npcId, HeroRelationType relationType,
        bool npcHasSpouse, int gameDay,
        Func<bool> hasNativeBond, Action<string>? log)
    {
        if (pending is { } ceremony)
        {
            if (ceremony.CommandId != commandId || !CanRunOption())
                return false;

            if (!hasNativeBond())
            {
                if (relationType == HeroRelationType.SPOUSE && gameDay - ceremony.StartDay < WeddingTimeoutDays
                    && HasWeddingParticipant(ceremony.NpcId))
                    return false;

                Reset();
                throw new InvalidOperationException($"Native {relationType} outcome was not observed for {npcId}.");
            }

            Reset();
            log?.Invoke($"Native {relationType} outcome verified for {npcId} ({commandId}).");
            return true;
        }

        if (hasNativeBond())
            return true;
        if (!CanRunOption())
            return false;
        if (!hooksReady)
            throw new InvalidOperationException("Native romance participant hooks are unavailable.");

        var table = EventTable;
        var options = OptionTable;
        if (table == null || options == null)
            return false;

        var events = new List<NativeGameEvent>();
        foreach (var id in PlayerBondEventCatalog.SelectEventIds(relationType, npcHasSpouse))
        {
            if (!table.TryGetValue(id, out var outcome) || outcome == null)
                throw new InvalidOperationException($"Vanilla romance GameEvent '{id}' was not found.");
            events.Add(outcome);
        }

        if (relationType == HeroRelationType.SPOUSE && HasWeddingParticipant())
            throw new InvalidOperationException("A native wedding already has a participant.");

        // Option resolves the source key through the interaction-option table.
        // Give this command its own participant list so the outcomes resolve
        // the accepted NPC even when no hero interaction window is open.
        var optionId = $"hvtk-romance-{commandId}";
        var participants = new NativeParticipants();
        participants.Add(npcId);
        var option = CreateOption(optionId, participants);
        options.Add(optionId, option);
        pending = new Ceremony(commandId, npcId, relationType, gameDay, options, option);

        try
        {
            active = new Attempt(optionId, relationType);
            var resolved = NativeConversationBindings.ResolveParticipants(NativeEventKind.Option, optionId, true);
            if (resolved == null || resolved.Count != 1 || resolved[0] != npcId)
                throw new InvalidOperationException($"Native {relationType} participant was not resolved to {npcId}.");

            foreach (var outcome in events)
                outcome.QueueOutcome(NativeEventKind.Option, optionId);

            var ids = string.Join(", ", events.Select(outcome => $"{outcome.EventId()}/{outcome.ActionKind()}"));
            log?.Invoke($"Native {relationType} participant resolved to {resolved[0]} and queued [{ids}] ({commandId}).");
        }
        catch
        {
            Reset();
            throw;
        }
        return false;
    }

    public static void Reset()
    {
        active = null;
        if (pending is not { } ceremony)
            return;

        pending = null;
        RestoreWeddingParticipants(ceremony);
        ceremony.Options.Remove(ceremony.Option.OptionId());
    }

    private static void Dispatching(NativeGameEvent __0)
    {
        if (IsTracked(__0))
            ObserveDispatch(__0);
    }

    private static void WritingRelation(NativeGameEvent __0, ref string? __1)
    {
        if (IsTracked(__0))
            __1 = BindConfessionTarget(__0, __1);
    }

    private static void ResolvedParticipants(NativeConversation __0, ref NativeParticipants? __result)
    {
        if (active?.Relation == HeroRelationType.SPOUSE &&
            __0?.ConversationId() == PlayerBondEventCatalog.WeddingConversationId)
            __result = BindWeddingParticipant(__0, __result);
    }

    private static void ResolveOpeningReply(ConversationCtrl __instance, bool __0, ref HeroRecord? __result)
    {
        // Only the opening reply uses the interaction partner in the wedding script.
        if (!__0 && pending is { Relation: HeroRelationType.SPOUSE, WeddingDispatched: true } ceremony &&
            __instance.m_conversationID == PlayerBondEventCatalog.WeddingConversationId &&
            __instance.CurrentLine() is { } line && line.SpeakerRole() == 1 && line.SpeakerIndex() == 0)
            __result = WorldInterop.FindHero(ceremony.NpcId) ?? __result;
    }

    private static bool IsTracked(NativeGameEvent? evt) =>
        active is { } attempt && evt != null &&
        (evt.SourceId() == attempt.OptionId ||
         attempt.Relation == HeroRelationType.SPOUSE &&
         (evt.SourceKind() == NativeEventKind.Mission &&
          PlayerBondEventCatalog.RomanceMissionIds.Contains(evt.SourceId()) ||
          evt.SourceKind() == NativeEventKind.Dialog &&
          evt.SourceId() == PlayerBondEventCatalog.WeddingConversationId));

    // Native option launches and dialogue outcomes use the interaction
    // queue. The bridge's general event gate checks the other queue.
    private static bool CanRunOption() => PlayerBondEventInterop.CanTrigger()
        && !InteractionEventRunning
        && InteractionEventQueueCount == 0;

    private static bool HasWeddingParticipant(string? npcId = null)
    {
        foreach (var missionId in PlayerBondEventCatalog.RomanceMissionIds)
        {
            var participants = NativeConversationBindings.ResolveParticipants(NativeEventKind.Mission, missionId, false);
            if (participants != null && participants.Count > 0 &&
                (npcId == null || participants[0] == npcId))
                return true;
        }

        return false;
    }

    private static void ObserveDispatch(NativeGameEvent evt)
    {
        if (pending is { Relation: HeroRelationType.SPOUSE } ceremony &&
            evt.SourceKind() == NativeEventKind.Option && evt.SourceId() == ceremony.Option.OptionId() &&
            evt.ActionKind() == NativeEventAction.UpdateMissionState &&
            evt.TargetMissionId() == PlayerBondEventCatalog.WeddingHoldMissionId && evt.TargetMissionState() == 2)
            ceremony.WeddingDispatched = true;
    }

    private static string? BindConfessionTarget(NativeGameEvent evt, string? resolvedNpc)
    {
        if (pending is { Relation: HeroRelationType.LOVER } ceremony &&
            evt.SourceKind() == NativeEventKind.Option && evt.SourceId() == ceremony.Option.OptionId() &&
            evt.ActionKind() == NativeEventAction.RelationUp &&
            (PlayerBondEventCatalog.ConfessUnmarriedEventIds.Contains(evt.EventId()) ||
             PlayerBondEventCatalog.ConfessMarriedEventIds.Contains(evt.EventId())))
            return ceremony.NpcId;

        return resolvedNpc;
    }

    private static NativeParticipants? BindWeddingParticipant(NativeConversation conversation, NativeParticipants? resolved)
    {
        if (pending is not { WeddingDispatched: true } ceremony ||
            conversation.SourceKind() != NativeEventKind.Mission ||
            conversation.SourceId() != PlayerBondEventCatalog.WeddingHoldMissionId ||
            conversation.ConversationId() != PlayerBondEventCatalog.WeddingConversationId)
            return resolved;

        if (resolved is { Count: > 0 } && resolved[0] == ceremony.NpcId)
            return resolved;

        // Use the native fallback list to preserve every role after the bride.
        // Keep the copy on the conversation so native events can add guests to it.
        var participants = new NativeParticipants();
        participants.Add(ceremony.NpcId);
        if (resolved != null)
            for (var index = 1; index < resolved.Count; index++)
                participants.Add(resolved[index]);

        RestoreWeddingParticipants(ceremony);
        ceremony.WeddingConversation = conversation;
        ceremony.OriginalParticipants = conversation.Participants();
        ceremony.BoundParticipants = participants;
        conversation.SetParticipants(participants);
        return participants;
    }

    private static void RestoreWeddingParticipants(Ceremony ceremony)
    {
        if (ceremony.WeddingConversation is { } conversation &&
            ceremony.BoundParticipants is { } bound && conversation.Participants()?.Pointer == bound.Pointer)
            conversation.SetParticipants(ceremony.OriginalParticipants);
    }
}
