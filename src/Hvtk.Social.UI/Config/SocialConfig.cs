using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Localization;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Hvtk.Social.UI.Config;

internal enum ShortcutModifier { None, Alt, Control, Shift }

/// <summary>
/// Single owner of all player-facing Social mod settings: the [UI] bindings shown
/// in the config file plus the live [Simulation] sliders forwarded to the bridge.
/// Bridges no longer touch BepInEx config themselves.
/// </summary>
internal sealed class SocialConfig : IDisposable
{
    private const string LegacyUiConfigId = "io.github.hvtklab.hero-social-ui";

    private readonly ConfigFile config;
    private readonly Action<SocialSettings> applySettings;
    private readonly ConfigEntry<int> interactions;
    private readonly ConfigEntry<int> interval;
    private readonly ConfigEntry<int> sworn;
    private readonly ConfigEntry<int> gap;
    private readonly ConfigEntry<int> decay;
    private readonly ConfigEntry<int> conflict;
    private readonly ConfigEntry<bool> allowPlayerSwornProposals;
    private readonly ConfigEntry<bool> allowPlayerRomanceProposals;
    private bool disposed;

    private SocialConfig(ConfigFile config, Action<SocialSettings> applySettings,
        ConfigEntry<KeyCode> shortcut, ConfigEntry<ShortcutModifier> modifier, ConfigEntry<LanguageChoice> language,
        ConfigEntry<int> interactions, ConfigEntry<int> interval, ConfigEntry<int> sworn,
        ConfigEntry<int> gap, ConfigEntry<int> decay, ConfigEntry<int> conflict,
        ConfigEntry<bool> allowPlayerSwornProposals, ConfigEntry<bool> allowPlayerRomanceProposals)
    {
        this.config = config;
        this.applySettings = applySettings;
        Shortcut = shortcut;
        Modifier = modifier;
        Language = language;
        this.interactions = interactions;
        this.interval = interval;
        this.sworn = sworn;
        this.gap = gap;
        this.decay = decay;
        this.conflict = conflict;
        this.allowPlayerSwornProposals = allowPlayerSwornProposals;
        this.allowPlayerRomanceProposals = allowPlayerRomanceProposals;
        config.SettingChanged += OnSettingChanged;
    }

    public ConfigEntry<KeyCode> Shortcut { get; }
    public ConfigEntry<ShortcutModifier> Modifier { get; }
    public ConfigEntry<LanguageChoice> Language { get; }

    public static SocialConfig Bind(ConfigFile config, Action<SocialSettings> applySettings)
    {
        // Read previous settings without registering an obsolete second key in TKManager.
        var key = KeyCode.U;
        var mod = ShortcutModifier.Alt;
        var lang = LanguageChoice.Auto;
        foreach (var path in new[] { Path.Combine(Paths.ConfigPath, LegacyUiConfigId + ".cfg"), config.ConfigFilePath })
        {
            if (!File.Exists(path)) continue;
            var previous = new ConfigFile(path, false) { SaveOnConfigSet = false };
            key = previous.Bind("UI", "SocialShortcut", key).Value;
            key = previous.Bind("UI", "SocialHotkey", key).Value;
            mod = previous.Bind("UI", "SocialModifier", mod).Value;
            lang = previous.Bind("UI", "Language", lang).Value;
        }
        if (key == KeyCode.J && mod == ShortcutModifier.Alt)
            key = KeyCode.U;

        var shortcut = config.Bind("UI", "SocialHotkey", key, "Main key for the social window. None disables the shortcut.");
        var modifier = config.Bind("UI", "SocialModifier", mod, "Modifier for the social window. None uses the main key alone.");
        var language = config.Bind("UI", "Language", lang, "Auto follows the game's language. Select Vietnamese for the ToMeoCam translation.");

        ConfigEntry<int> BindSimulation(string name, int initial, int min, int max, string description) =>
            config.Bind("Simulation", name, initial,
                new ConfigDescription(description, new AcceptableValueRange<int>(min, max), "live"));

        ConfigEntry<bool> BindSimulationToggle(string name, bool initial, string description) =>
            config.Bind("Simulation", name, initial, new ConfigDescription(description, null, "live"));

        var defaults = new SocialSettings();
        var bound = new SocialConfig(config, applySettings, shortcut, modifier, language,
            BindSimulation("InteractionsPerHeroPerYear", defaults.InteractionsPerHeroPerYear, 6, 30,
                "Target number of social interactions per hero each year."),
            BindSimulation("SocialIntervalDays", defaults.SocialIntervalDays, 3, 30,
                "Days between social rounds."),
            BindSimulation("MaxSwornSiblings", defaults.MaxSwornSiblings, 1, 10,
                "Maximum sworn siblings per NPC."),
            BindSimulation("MaxRomanceAgeGap", defaults.MaxRomanceAgeGap, 5, 50,
                "Maximum age gap in years for romance and marriage."),
            BindSimulation("AnnualDecayRatePercent", defaults.AnnualDecayRatePercent, 0, 20,
                "Annual affinity decay after a year of inactivity. Set to 0 to disable."),
            BindSimulation("ConflictLevel", 2, 1, 3, "Argument frequency: 1 low, 2 normal, 3 high."),
            BindSimulationToggle("AllowPlayerSwornProposals", defaults.AllowPlayerSwornProposals,
                "Allow NPCs to propose sworn brotherhood to the player. Turn off to block player sworn prompts while keeping NPC-to-NPC oaths active."),
            BindSimulationToggle("AllowPlayerRomanceProposals", defaults.AllowPlayerRomanceProposals,
                "Allow NPCs to send confession, marriage, and love-rival prompts to the player. Turn off to block player romance prompts while keeping NPC-to-NPC romance active."));
        bound.Apply();
        return bound;
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        config.SettingChanged -= OnSettingChanged;
    }

    private void OnSettingChanged(object? sender, SettingChangedEventArgs args)
    {
        if (args.ChangedSetting.Definition.Section == "Simulation")
            Apply();
    }

    private void Apply() => applySettings(new SocialSettings(
        interactions.Value, interval.Value, sworn.Value, gap.Value, decay.Value,
        conflict.Value switch { 1 => "LOW", 3 => "HIGH", _ => "NORMAL" },
        allowPlayerSwornProposals.Value, allowPlayerRomanceProposals.Value));
}
