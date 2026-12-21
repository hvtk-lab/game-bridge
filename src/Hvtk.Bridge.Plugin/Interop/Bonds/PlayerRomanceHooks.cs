using BepInEx.Logging;
using HarmonyLib;
using Hvtk.Bridge.Wire;
using NativeEvent = KGBFGEDMIEI;
using NativeEventKind = ICOAFCDEMMP;
using NativeParticipants = Il2CppSystem.Collections.Generic.List<string>;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class PlayerRomanceHooks
{
    private sealed record Attempt(string CommandId, string NpcId, string OptionId, HeroRelationType Relation);

    private static Attempt? active;

    public static bool Ready { get; private set; }

    public static void Install(Harmony harmony, ManualLogSource logger)
    {
        Ready = false;
        try
        {
            Patch(typeof(PHGCCAEHCHB), nameof(PHGCCAEHCHB.FCDAOHNJPPK),
                new[] { typeof(NativeEvent) }, prefix: nameof(Dispatching));
            Patch(typeof(PHGCCAEHCHB), "GFHCLLNLBGK",
                new[] { typeof(NativeEvent), typeof(string) },
                prefix: nameof(WritingRelation));
            Patch(typeof(GPMDEKDINCE), nameof(GPMDEKDINCE.LCBAGHMAJOM),
                new[] { typeof(GPMDEKDINCE), typeof(bool) }, postfix: nameof(ResolvedParticipants));
            Ready = true;
        }
        catch (Exception ex)
        {
            Ready = false;
            logger.LogWarning($"Romance hook installation failed: {ex.Message}");
        }

        void Patch(Type type, string method, Type[] arguments, string? prefix = null, string? postfix = null)
        {
            var original = AccessTools.Method(type, method, arguments)
                ?? throw new MissingMethodException(type.Name, method);
            harmony.Patch(original,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(PlayerRomanceHooks), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(PlayerRomanceHooks), postfix));
        }
    }

    public static void Start(string commandId, string npcId, string optionId, HeroRelationType relation)
    {
        active = new Attempt(commandId, npcId, optionId, relation);
    }

    public static void Reset()
    {
        active = null;
    }

    private static void Dispatching(NativeEvent __0)
    {
        if (IsTracked(__0))
            PlayerRomanceBondInterop.ObserveDispatch(__0);
    }

    private static void WritingRelation(NativeEvent __0, ref string? __1)
    {
        if (IsTracked(__0))
            __1 = PlayerRomanceBondInterop.BindConfessionTarget(__0, __1);
    }

    private static void ResolvedParticipants(GPMDEKDINCE __0, ref NativeParticipants? __result)
    {
        if (active?.Relation == HeroRelationType.SPOUSE &&
            __0?.GNBJMIDPNMF == PlayerBondEventCatalog.WeddingConversationId)
            __result = PlayerRomanceBondInterop.BindWeddingParticipant(__0, __result);
    }

    private static bool IsTracked(NativeEvent? evt) =>
        active is { } attempt && evt != null &&
        (evt.AJHILBJPAIA == attempt.OptionId ||
         attempt.Relation == HeroRelationType.SPOUSE &&
         (evt.HEAHBKAPAJH == NativeEventKind.Mission &&
          PlayerBondEventCatalog.RomanceMissionIds.Contains(evt.AJHILBJPAIA) ||
          evt.HEAHBKAPAJH == NativeEventKind.Dialog &&
          evt.AJHILBJPAIA == PlayerBondEventCatalog.WeddingConversationId));
}
