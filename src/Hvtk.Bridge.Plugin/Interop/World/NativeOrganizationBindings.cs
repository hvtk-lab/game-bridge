using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Wire;
using ClanRecord = COFAFGHCFPE;
using PlayerContext = FDJBDOAONLG;

namespace Hvtk.Bridge.Game.Interop.World;

/// <summary>
/// Direct bindings for live clan (<c>COFAFGHCFPE</c>) and player household (<c>FDJBDOAONLG</c>) rosters.
/// Verified against build 27142855 ISIL (<c>MFOHPLAPPMK</c>, <c>BJKBMIBJOOD</c>, <c>OJGMGOJBPGK</c>,
/// <c>COFAFGHCFPE.GNBJMIDPNMF</c>, <c>COFAFGHCFPE.FHOEIEHGOGH</c>).
/// </summary>
internal static class NativeOrganizationBindings
{
    public static IReadOnlyDictionary<string, NativeClanSnapshot>? CaptureLiveClans() =>
        OrganizationReader.ReadLiveClans(() =>
        {
            var list = PlayerContext.MFOHPLAPPMK;
            if (list == null) return null;
            var result = new List<OrganizationReader.RawClan>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                var clan = list[i];
                if (clan == null) throw new InvalidOperationException("Null clan entry in MFOHPLAPPMK.");
                result.Add(new OrganizationReader.RawClan(
                    ReadId: () => clan.GNBJMIDPNMF,
                    ReadOrderedMembers: () => Enumerate(clan.FHOEIEHGOGH)));
            }
            return result;
        });

    public static NativeHouseholdSnapshot? CapturePlayerHousehold(string principalHeroId) =>
        OrganizationReader.ReadPlayerHousehold(
            principalHeroId,
            readRetainers: () => Enumerate(PlayerContext.BJKBMIBJOOD),
            readBorrowedRetainers: () => EnumeratePositiveKeys(PlayerContext.OJGMGOJBPGK));

    private static IEnumerable<string>? Enumerate(Il2CppSystem.Collections.Generic.List<string>? list)
    {
        if (list == null) return null;
        var items = new List<string>(list.Count);
        for (var i = 0; i < list.Count; i++)
            items.Add(list[i]);
        return items;
    }

    private static IEnumerable<string>? EnumeratePositiveKeys(Il2CppSystem.Collections.Generic.Dictionary<string, int>? dict)
    {
        if (dict == null) return null;
        var items = new List<string>(dict.Count);
        foreach (var entry in dict)
        {
            if (entry.Value > 0)
                items.Add(entry.Key);
        }
        return items;
    }
}
