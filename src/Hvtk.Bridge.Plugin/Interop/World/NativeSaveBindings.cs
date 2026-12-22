using Hvtk.Bridge.Game.Interop.Runtime;
using HeroRecord = COAEICEFHJA;
using SaveLoadController = PFGMMOAKHML;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class NativeSaveBindings
{
    public static readonly NativeMethodBinding ReadHero = new(
        typeof(HeroRecord), nameof(HeroRecord.DEACJDKOLPL), typeof(Il2CppSystem.IO.BinaryReader), typeof(int));

    public static readonly NativeMethodBinding LoadSlot = new(
        typeof(SaveLoadController), nameof(SaveLoadController.EEHOLPAEBDE), typeof(int));

    public static readonly NativeMethodBinding BuildHeroRelations = new(
        typeof(UI_HeroInfoUI), nameof(UI_HeroInfoUI.BBHFPHBFBMO));

    public static readonly NativeMethodBinding LookUpHeroRelation = new(
        typeof(HeroRecord), nameof(HeroRecord.AEGOGDEFHJD), typeof(string), typeof(int).MakeByRefType());
}
