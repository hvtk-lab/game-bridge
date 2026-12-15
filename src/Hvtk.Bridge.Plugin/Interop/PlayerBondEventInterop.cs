using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop;

internal static class PlayerBondEventInterop
{
    public static bool CanTrigger() =>
        WorldInterop.CanShowSocialUi()
        && JCCFMNEPIHL.OPNGLDBBCHO == null
        && !PHGCCAEHCHB.AABCMOBBGAL
        && (PHGCCAEHCHB.EDAMAMOHNIH == null || PHGCCAEHCHB.EDAMAMOHNIH.Count == 0);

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
            return false;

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
