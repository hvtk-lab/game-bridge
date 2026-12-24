using BondEntry = BLMMJJOKCIG;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class NativeBondEntryBindings
{
    public static string PartnerId(this BondEntry entry) => entry.GNBJMIDPNMF;

    public static int Score(this BondEntry entry) => entry.CCEPLGKOGKF;

    public static BondEntry CreateBondEntry(string partnerId, int score) =>
        new() { GNBJMIDPNMF = partnerId, CCEPLGKOGKF = score };
}
