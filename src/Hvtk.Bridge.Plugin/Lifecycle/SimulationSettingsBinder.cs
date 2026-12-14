using BepInEx.Configuration;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Lifecycle;

internal static class SimulationSettingsBinder
{
    public static void Bind(ConfigFile config, BridgeConnection target)
    {
        ConfigEntry<int> Bind(string name, int initial, int min, int max, string description) =>
            config.Bind("Simulation", name, initial,
                new ConfigDescription(description, new AcceptableValueRange<int>(min, max), "live"));

        var defaults = new SocialSettings();
        var interactions = Bind("InteractionsPerHeroPerYear", defaults.InteractionsPerHeroPerYear, 6, 30,
            "Target number of social interactions per hero each year.");
        var interval = Bind("SocialIntervalDays", defaults.SocialIntervalDays, 3, 30,
            "Days between social rounds.");
        var sworn = Bind("MaxSwornSiblings", defaults.MaxSwornSiblings, 1, 10,
            "Maximum sworn siblings per NPC.");
        var gap = Bind("MaxRomanceAgeGap", defaults.MaxRomanceAgeGap, 5, 50,
            "Maximum age gap in years for romance and marriage.");
        var decay = Bind("AnnualDecayRatePercent", defaults.AnnualDecayRatePercent, 0, 20,
            "Annual affinity decay after a year of inactivity. Set to 0 to disable.");
        var conflict = Bind("ConflictLevel", 2, 1, 3, "Argument frequency: 1 low, 2 normal, 3 high.");

        void Apply() => target.SetSocialSettings(new SocialSettings(
            interactions.Value, interval.Value, sworn.Value, gap.Value, decay.Value,
            conflict.Value switch { 1 => "LOW", 3 => "HIGH", _ => "NORMAL" }));

        Apply();
        config.SettingChanged += (_, args) =>
        {
            if (args.ChangedSetting.Definition.Section == "Simulation")
                Apply();
        };
    }
}
