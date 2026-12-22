using HeroRecord = COAEICEFHJA;
using NativeWorldState = FDJBDOAONLG;
using NativeGameData = OOAOLFDEOIM;
using NativeCityTable = AKPDLMELHJO;
using NativeCity = DPEPLODJFLG;
using NativeGameUtilities = JGPEBEJLCDM;
using NativeSettings = KOGPOGOOCEH;
using NativeLanguage = JGGHOCOHFOI;
using NativeConditionChecker = CNEEFPNMABM;
using NativeEventKind = ICOAFCDEMMP;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeWorldBindings
{
    public static HeroRecord? PlayerHero => NativeWorldState.MLPIBOOODNN;
    public static Il2CppSystem.Collections.Generic.Dictionary<string, HeroRecord>? HeroRoster => NativeGameData.DBFAOPOHEEP;
    public static Il2CppSystem.Collections.Generic.Dictionary<string, NativeCity>? Cities => NativeCityTable.GLCKKGJNMFO;
    public static int Year() => NativeWorldState.BPKIPEOHPLF();
    public static int Month() => NativeWorldState.JMBMOLPLHEE();
    public static int Day() => NativeWorldState.HEFHGCJOGCE();
    public static string? ScenarioKey => NativeWorldState.MAFILNACDDD?.ICNMNMIAOIJ?.GNBJMIDPNMF;

    public static string CityId(this NativeCity city) => city.GNBJMIDPNMF;
    public static string CityName(this NativeCity city) => city.JMJGHPPALCM(false);
    public static Il2CppSystem.Collections.Generic.Dictionary<string, HeroRecord>? MenuRoster => UI_HeroInfoUI.EJOKPGMDLAF;

    public static bool HasToastMethod() => typeof(NativeGameUtilities).GetMethods()
        .Any(method => method.Name == nameof(NativeGameUtilities.JHHJANLFFIO));

    public static void ShowToast(string message) =>
        NativeGameUtilities.JHHJANLFFIO(message, 4.5f, false, false, false);

    public static NativeLanguage Language => NativeSettings.PEKODDNGKOH;

    public static bool CheckCondition(string expression, NativeEventKind kind, string id, string argument) =>
        NativeConditionChecker.AEALBPBCFNL(expression, kind, id, argument);
}
