using Hvtk.Bridge.Wire;
using NativeEventDispatcher = PHGCCAEHCHB;
using NativeGameData = OOAOLFDEOIM;
using NativeEventKind = ICOAFCDEMMP;
using NativeGameEvent = KGBFGEDMIEI;
using NativeOption = BGDONOEJHKH;
using NativeOptionTable = Il2CppSystem.Collections.Generic.Dictionary<string, BGDONOEJHKH>;
using NativeParticipants = Il2CppSystem.Collections.Generic.List<string>;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerRomanceBondInterop
{
    private const int WeddingTimeoutDays = 30;

    private sealed record Ceremony(string CommandId, string NpcId, HeroRelationType Relation, int StartDay,
        NativeOptionTable Options, NativeOption Option)
    {
        public bool WeddingDispatched { get; set; }
        public GPMDEKDINCE? WeddingConversation { get; set; }
        public NativeParticipants? OriginalParticipants { get; set; }
        public NativeParticipants? BoundParticipants { get; set; }
    }

    private static Ceremony? pending;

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
        if (!PlayerRomanceHooks.Ready)
            throw new InvalidOperationException("Native romance participant hooks are unavailable.");

        var table = NativeGameData.MKFFCDOAEEK;
        var options = NativeGameData.IFGKANPKFAN;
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
        var option = new NativeOption { FIBHPKALEOA = optionId, DLMCNMFMEKC = participants };
        options.Add(optionId, option);
        pending = new Ceremony(commandId, npcId, relationType, gameDay, options, option);

        try
        {
            PlayerRomanceHooks.Start(commandId, npcId, optionId, relationType);
            var resolved = JGPEBEJLCDM.LCBAGHMAJOM(NativeEventKind.Option, optionId, true);
            if (resolved == null || resolved.Count != 1 || resolved[0] != npcId)
                throw new InvalidOperationException($"Native {relationType} participant was not resolved to {npcId}.");

            foreach (var outcome in events)
                outcome.LBBADOIKODL(NativeEventKind.Option, optionId);

            var ids = string.Join(", ", events.Select(outcome => $"{outcome.GNBJMIDPNMF}/{outcome.FHBOOEPDNKJ}"));
            log?.Invoke($"Native {relationType} participant resolved to {resolved[0]} and queued [{ids}] ({commandId}).");
        }
        catch
        {
            Reset();
            throw;
        }
        return false;
    }

    // Native option launches and dialogue outcomes use the interaction
    // queue. The bridge's general event gate checks the other queue.
    private static bool CanRunOption() => PlayerBondEventInterop.CanTrigger()
        && !NativeEventDispatcher.OGIOBCKDKHO
        && (NativeEventDispatcher.KBDEIKAJOOG?.Count ?? 0) == 0;

    private static bool HasWeddingParticipant(string? npcId = null)
    {
        foreach (var missionId in PlayerBondEventCatalog.RomanceMissionIds)
        {
            var participants = JGPEBEJLCDM.LCBAGHMAJOM(NativeEventKind.Mission, missionId, false);
            if (participants != null && participants.Count > 0 &&
                (npcId == null || participants[0] == npcId))
                return true;
        }

        return false;
    }

    public static void ObserveDispatch(NativeGameEvent evt)
    {
        if (pending is { Relation: HeroRelationType.SPOUSE } ceremony &&
            evt.HEAHBKAPAJH == NativeEventKind.Option && evt.AJHILBJPAIA == ceremony.Option.FIBHPKALEOA &&
            evt.FHBOOEPDNKJ == OBFFLBPEDED.UpdateMissionState &&
            evt.PLDAIBHJPHL == PlayerBondEventCatalog.WeddingHoldMissionId && evt.EFEBPMHDAOP == 2)
            ceremony.WeddingDispatched = true;
    }

    public static string? BindConfessionTarget(NativeGameEvent evt, string? resolvedNpc)
    {
        if (pending is { Relation: HeroRelationType.LOVER } ceremony &&
            evt.HEAHBKAPAJH == NativeEventKind.Option && evt.AJHILBJPAIA == ceremony.Option.FIBHPKALEOA &&
            evt.FHBOOEPDNKJ == OBFFLBPEDED.RelationUp &&
            (PlayerBondEventCatalog.ConfessUnmarriedEventIds.Contains(evt.GNBJMIDPNMF) ||
             PlayerBondEventCatalog.ConfessMarriedEventIds.Contains(evt.GNBJMIDPNMF)))
            return ceremony.NpcId;

        return resolvedNpc;
    }

    public static NativeParticipants? BindWeddingParticipant(GPMDEKDINCE conversation, NativeParticipants? resolved)
    {
        if (pending is not { WeddingDispatched: true } ceremony ||
            conversation.LOCMDHBKDNG != NativeEventKind.Mission ||
            conversation.AJHILBJPAIA != PlayerBondEventCatalog.WeddingHoldMissionId ||
            conversation.GNBJMIDPNMF != PlayerBondEventCatalog.WeddingConversationId)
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
        ceremony.OriginalParticipants = conversation.DLMCNMFMEKC;
        ceremony.BoundParticipants = participants;
        conversation.DLMCNMFMEKC = participants;
        return participants;
    }

    public static void Reset()
    {
        PlayerRomanceHooks.Reset();
        if (pending is not { } ceremony)
            return;

        pending = null;
        RestoreWeddingParticipants(ceremony);
        ceremony.Options.Remove(ceremony.Option.FIBHPKALEOA);
    }

    private static void RestoreWeddingParticipants(Ceremony ceremony)
    {
        if (ceremony.WeddingConversation is { } conversation &&
            ceremony.BoundParticipants is { } bound && conversation.DLMCNMFMEKC?.Pointer == bound.Pointer)
            conversation.DLMCNMFMEKC = ceremony.OriginalParticipants;
    }
}
