using Hvtk.Bridge.Wire;
namespace Hvtk.Bridge.Game;

internal static class NativeMetrics
{
    // These fields and mutators back the installed build's four player relation counters.
    public static RelationMetrics Read(COAEICEFHJA npc, string playerId) =>
        new(npc.AEGOGDEFHJD(playerId), npc.CKPOBNJJCOL, npc.FFNKNEOPCEI, npc.LEGJPLMMDKJ);

    public static void Apply(COAEICEFHJA npc, string playerId, RelationMetrics delta)
    {
        var originalFavor = npc.AEGOGDEFHJD(playerId);
        if (delta.Respect != 0)
            npc.DMKBMLDFPNF(delta.Respect, false);
        if (delta.Gratitude != 0)
            npc.DIDALFKPLKP(delta.Gratitude, false);
        if (delta.Approval != 0)
            npc.BNFCIGPNOKO(delta.Approval, false);

        var residualFavor = delta.Favor - (npc.AEGOGDEFHJD(playerId) - originalFavor);
        if (residualFavor != 0)
            npc.NNFFLLGBNGB(0f, residualFavor, false);
    }
}
