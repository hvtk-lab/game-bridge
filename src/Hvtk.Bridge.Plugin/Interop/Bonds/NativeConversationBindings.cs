using Hvtk.Bridge.Game.Interop.Runtime;
using NativeConversation = GPMDEKDINCE;
using NativeConversationLine = FLFOPDKOENC;
using NativeEvent = KGBFGEDMIEI;
using NativeEventDispatcher = PHGCCAEHCHB;
using NativeEventKind = ICOAFCDEMMP;
using NativeEventAction = OBFFLBPEDED;
using NativeParticipantResolver = JGPEBEJLCDM;
using NativeParticipants = Il2CppSystem.Collections.Generic.List<string>;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class NativeConversationBindings
{
    public static readonly NativeMethodBinding DispatchSwornEvent = new(
        typeof(NativeEventDispatcher), nameof(NativeEventDispatcher.GINGEDNDBLF), typeof(NativeEvent));

    public static readonly NativeMethodBinding DispatchInteractionEvent = new(
        typeof(NativeEventDispatcher), nameof(NativeEventDispatcher.FCDAOHNJPPK), typeof(NativeEvent));

    public static readonly NativeMethodBinding WriteInteractionRelation = new(
        typeof(NativeEventDispatcher), "GFHCLLNLBGK", typeof(NativeEvent), typeof(string));

    public static readonly NativeMethodBinding ResolveConversationParticipants = new(
        typeof(NativeConversation), nameof(NativeConversation.LCBAGHMAJOM), typeof(NativeConversation), typeof(bool));

    public static readonly NativeMethodBinding ResolveConversationSpeaker = new(
        typeof(ConversationCtrl), nameof(ConversationCtrl.PKPDJBHGFGM), typeof(bool));

    public static string ConversationId(this NativeConversation conversation) => conversation.GNBJMIDPNMF;
    public static NativeEventKind SourceKind(this NativeConversation conversation) => conversation.LOCMDHBKDNG;
    public static string SourceId(this NativeConversation conversation) => conversation.AJHILBJPAIA;
    public static NativeParticipants Participants(this NativeConversation conversation) => conversation.DLMCNMFMEKC;
    public static void SetParticipants(this NativeConversation conversation, NativeParticipants? participants) =>
        conversation.DLMCNMFMEKC = participants;

    public static NativeConversationLine CurrentLine(this ConversationCtrl controller) => controller.JPCDDKBJJPB;
    public static int SpeakerRole(this NativeConversationLine line) => line.NNGAAODNMHN;
    public static int SpeakerIndex(this NativeConversationLine line) => line.JNBPJIFKOCO;

    public static string EventId(this NativeEvent evt) => evt.GNBJMIDPNMF;
    public static NativeEventKind SourceKind(this NativeEvent evt) => evt.HEAHBKAPAJH;
    public static string SourceId(this NativeEvent evt) => evt.AJHILBJPAIA;
    public static NativeEventAction ActionKind(this NativeEvent evt) => evt.FHBOOEPDNKJ;
    public static string TargetMissionId(this NativeEvent evt) => evt.PLDAIBHJPHL;
    public static int TargetMissionState(this NativeEvent evt) => evt.EFEBPMHDAOP;

    public static NativeParticipants ResolveParticipants(NativeEventKind kind, string sourceId, bool useFallback) =>
        NativeParticipantResolver.LCBAGHMAJOM(kind, sourceId, useFallback);

    public static void QueueOutcome(this NativeEvent evt, NativeEventKind kind, string sourceId) =>
        evt.LBBADOIKODL(kind, sourceId);
}
