using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Localization;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Hvtk.Social.UI.Config;

internal enum ShortcutModifier { None = 0, Alt = 1, Control = 2, Shift = 3 }

/// <summary>
/// Single owner of all player-facing Social mod settings: the [UI] hotkey bindings
/// and live [Simulation] controls shown in F10 (TKManager), plus the UI language
/// preference persisted privately (changed directly from the Social Window top bar).
/// </summary>
internal sealed class SocialConfig : IDisposable
{
    private const string LegacyUiConfigId = "io.github.hvtklab.hero-social-ui";
    private const string UiPrefsFileName = "hvtk-social-ui.prefs";

    private readonly ConfigFile config;
    private readonly Action<SocialSettings> applySettings;
    private readonly ConfigEntry<int> modifier;
    private readonly ConfigEntry<int> interactions;
    private readonly ConfigEntry<int> interval;
    private readonly ConfigEntry<int> sworn;
    private readonly ConfigEntry<int> gap;
    private readonly ConfigEntry<int> decay;
    private readonly ConfigEntry<int> conflict;
    private readonly ConfigEntry<bool> allowPlayerSwornProposals;
    private readonly ConfigEntry<bool> allowPlayerRomanceProposals;
    private readonly ConfigEntry<bool> showNpcMilestoneNotifications;
    private bool disposed;

    private SocialConfig(ConfigFile config, Action<SocialSettings> applySettings,
        ConfigEntry<KeyCode> shortcut, ConfigEntry<int> modifier, ConfigEntry<LanguageChoice> language,
        ConfigEntry<int> interactions, ConfigEntry<int> interval, ConfigEntry<int> sworn,
        ConfigEntry<int> gap, ConfigEntry<int> decay, ConfigEntry<int> conflict,
        ConfigEntry<bool> allowPlayerSwornProposals, ConfigEntry<bool> allowPlayerRomanceProposals,
        ConfigEntry<bool> showNpcMilestoneNotifications)
    {
        this.config = config;
        this.applySettings = applySettings;
        Shortcut = shortcut;
        this.modifier = modifier;
        Language = language;
        this.interactions = interactions;
        this.interval = interval;
        this.sworn = sworn;
        this.gap = gap;
        this.decay = decay;
        this.conflict = conflict;
        this.allowPlayerSwornProposals = allowPlayerSwornProposals;
        this.allowPlayerRomanceProposals = allowPlayerRomanceProposals;
        this.showNpcMilestoneNotifications = showNpcMilestoneNotifications;
        config.SettingChanged += OnSettingChanged;
    }

    public ConfigEntry<KeyCode> Shortcut { get; }
    public ShortcutModifier Modifier => (ShortcutModifier)Math.Clamp(modifier.Value, 0, 3);
    public ConfigEntry<LanguageChoice> Language { get; }

    public static SocialConfig Bind(ConfigFile config, Action<SocialSettings> applySettings)
    {
        // Read previous settings without registering obsolete keys in TKManager.
        var key = KeyCode.U;
        var mod = ShortcutModifier.Alt;
        var lang = LanguageChoice.Auto;
        var prefsPath = Path.Combine(Paths.ConfigPath, UiPrefsFileName);
        foreach (var path in new[] { Path.Combine(Paths.ConfigPath, LegacyUiConfigId + ".cfg"), config.ConfigFilePath, prefsPath })
        {
            if (!File.Exists(path)) continue;
            var previous = new ConfigFile(path, false) { SaveOnConfigSet = false };
            key = previous.Bind("UI", "SocialShortcut", key).Value;
            key = previous.Bind("UI", "SocialHotkey", key).Value;
            mod = ReadModifier(previous, mod);
            lang = previous.Bind("UI", "Language", lang).Value;
        }
        if (key == KeyCode.J && mod == ShortcutModifier.Alt)
            key = KeyCode.U;

        // Persist UI language privately so F10 does not display a redundant read-only enum card;
        // players switch language directly from the Social Window top bar.
        var prefs = new ConfigFile(prefsPath, true);
        var language = prefs.Bind("UI", "Language", lang, "Saved Social Window display language.");

        var resolvedLang = lang == LanguageChoice.Auto ? SocialLanguage.GameLanguage() : lang;
        var text = new SocialLanguage(resolvedLang);
        string Desc(string configKey) => text.Text($"config.{configKey}");

        var shortcut = config.Bind("UI", "SocialHotkey", key, new ConfigDescription(Desc("SocialHotkey"), null, "live"));
        var modifier = config.Bind("UI", "SocialModifier", (int)mod,
            new ConfigDescription(Desc("SocialModifier"), new AcceptableValueRange<int>(0, 3), "live"));

        ConfigEntry<int> BindSimulation(string name, int initial, int min, int max) =>
            config.Bind("Simulation", name, initial,
                new ConfigDescription(Desc(name), new AcceptableValueRange<int>(min, max), "live"));

        ConfigEntry<bool> BindSimulationToggle(string name, bool initial) =>
            config.Bind("Simulation", name, initial, new ConfigDescription(Desc(name), null, "live"));

        var defaults = new SocialSettings();
        var bound = new SocialConfig(config, applySettings, shortcut, modifier, language,
            BindSimulation("InteractionsPerHeroPerYear", defaults.InteractionsPerHeroPerYear, 6, 30),
            BindSimulation("SocialIntervalDays", defaults.SocialIntervalDays, 3, 30),
            BindSimulation("MaxSwornSiblings", defaults.MaxSwornSiblings, 1, 10),
            BindSimulation("MaxRomanceAgeGap", defaults.MaxRomanceAgeGap, 5, 50),
            BindSimulation("AnnualDecayRatePercent", defaults.AnnualDecayRatePercent, 0, 20),
            BindSimulation("ConflictLevel", 2, 0, 3),
            BindSimulationToggle("AllowPlayerSwornProposals", defaults.AllowPlayerSwornProposals),
            BindSimulationToggle("AllowPlayerRomanceProposals", defaults.AllowPlayerRomanceProposals),
            BindSimulationToggle("ShowNpcMilestoneNotifications", defaults.ShowNpcMilestoneNotifications));
        bound.Apply();
        return bound;
    }

    private static ShortcutModifier ReadModifier(ConfigFile source, ShortcutModifier fallback)
    {
        var raw = source.Bind("UI", "SocialModifier", fallback.ToString()).Value?.Trim();
        if (string.IsNullOrEmpty(raw))
            return fallback;
        if (int.TryParse(raw, out var numeric) && numeric is >= 0 and <= 3)
            return (ShortcutModifier)numeric;
        return Enum.TryParse<ShortcutModifier>(raw, ignoreCase: true, out var parsed) ? parsed : fallback;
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
        conflict.Value switch { 0 => "NONE", 1 => "LOW", 3 => "HIGH", _ => "NORMAL" },
        allowPlayerSwornProposals.Value, allowPlayerRomanceProposals.Value, showNpcMilestoneNotifications.Value));
}
