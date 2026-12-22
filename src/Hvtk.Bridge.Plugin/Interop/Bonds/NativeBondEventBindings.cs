using NativeEvent = KGBFGEDMIEI;
using NativeDispatcher = PHGCCAEHCHB;
using NativeEventKind = ICOAFCDEMMP;
using NativeGameData = OOAOLFDEOIM;
using NativeOption = BGDONOEJHKH;
using NativeWorldScene = JCCFMNEPIHL;
using NativeParticipants = Il2CppSystem.Collections.Generic.List<string>;

namespace Hvtk.Bridge.Game.Interop.Bonds;

internal static class NativeBondEventBindings
{
    public static WorldSceneCtrl? WorldMapScene => NativeWorldScene.OPNGLDBBCHO;
    public static bool VanillaEventRunning => NativeDispatcher.AABCMOBBGAL;
    public static int VanillaEventQueueCount => NativeDispatcher.EDAMAMOHNIH?.Count ?? 0;
    public static bool InteractionEventRunning => NativeDispatcher.OGIOBCKDKHO;
    public static int InteractionEventQueueCount => NativeDispatcher.KBDEIKAJOOG?.Count ?? 0;

    public static Il2CppSystem.Collections.Generic.Dictionary<string, NativeEvent>? EventTable => NativeGameData.MKFFCDOAEEK;
    public static Il2CppSystem.Collections.Generic.Dictionary<string, NativeOption>? OptionTable => NativeGameData.IFGKANPKFAN;

    public static NativeOption CreateOption(string optionId, NativeParticipants participants) =>
        new() { FIBHPKALEOA = optionId, DLMCNMFMEKC = participants };

    public static string OptionId(this NativeOption option) => option.FIBHPKALEOA;

    public static void PrepareVanillaQueue(string npcId)
    {
        NativeDispatcher.EDAMAMOHNIH ??= new Il2CppSystem.Collections.Generic.Queue<NativeEvent>();
        NativeDispatcher.DLINFOHJKMH = npcId;
    }

    public static void EnqueueVanillaEvent(this NativeEvent evt, string npcId)
    {
        evt.HEAHBKAPAJH = NativeEventKind.Other;
        evt.AJHILBJPAIA = npcId;
        evt.LHKOCBLEJHK = false;
        NativeDispatcher.EDAMAMOHNIH.Enqueue(evt);
    }
}
