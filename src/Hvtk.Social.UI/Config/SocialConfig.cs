using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Localization;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Hvtk.Social.UI.Config;

internal enum ShortcutModifier { None = 0, Alt = 1, Control = 2, Shift = 3 }

/// <summary>
/// Single owner of all player-facing Social mod settings shown in F10 (TKManager):
/// [Simulation] numeric tuning (6 items = 1 page), [Proposals] player-prompt gates,
/// [Interface] display language, modifier & milestone banners, and the hotkey auto-grouped under Hotkeys.
/// </summary>
internal sealed class SocialConfig : IDisposable
{
    private const string LegacyUiConfigId = "io.github.hvtklab.hero-social-ui";
    private const string UiPrefsFileName = "hvtk-social-ui.prefs";
    private const string SimulationSection = "Simulation";
    private const string ProposalsSection = "Proposals";
    private const string InterfaceSection = "Interface";

    private readonly ConfigFile config;
    private readonly Action<SocialSettings> applySettings;
    private readonly Action<LanguageChoice>? onLanguageChanged;
    private readonly ConfigEntry<int> modifier;
    private readonly ConfigEntry<int> language;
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

    private SocialConfig(ConfigFile config, Action<SocialSettings> applySettings, Action<LanguageChoice>? onLanguageChanged,
        ConfigEntry<KeyCode> shortcut, ConfigEntry<int> modifier, ConfigEntry<int> language,
        ConfigEntry<int> interactions, ConfigEntry<int> interval, ConfigEntry<int> sworn,
        ConfigEntry<int> gap, ConfigEntry<int> decay, ConfigEntry<int> conflict,
        ConfigEntry<bool> allowPlayerSwornProposals, ConfigEntry<bool> allowPlayerRomanceProposals,
        ConfigEntry<bool> showNpcMilestoneNotifications)
    {
        this.config = config;
        this.applySettings = applySettings;
        this.onLanguageChanged = onLanguageChanged;
        Shortcut = shortcut;
        this.modifier = modifier;
        this.language = language;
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
    public LanguageChoice Language => (LanguageChoice)Math.Clamp(language.Value, 0, 6);

    public static SocialConfig Bind(ConfigFile config, Action<SocialSettings> applySettings, Action<LanguageChoice>? onLanguageChanged = null)
    {
        var defaults = new SocialSettings();

        // Read previous settings without registering obsolete keys in TKManager.
        var key = KeyCode.U;
        var mod = ShortcutModifier.Alt;
        var lang = LanguageChoice.Auto;
        var legacyAllowSworn = defaults.AllowPlayerSwornProposals;
        var legacyAllowRomance = defaults.AllowPlayerRomanceProposals;
        var legacyShowBanners = defaults.ShowNpcMilestoneNotifications;
        var prefsPath = Path.Combine(Paths.ConfigPath, UiPrefsFileName);
        foreach (var path in new[] { Path.Combine(Paths.ConfigPath, LegacyUiConfigId + ".cfg"), config.ConfigFilePath, prefsPath })
        {
            if (!File.Exists(path)) continue;
            var previous = new ConfigFile(path, false) { SaveOnConfigSet = false };
            key = previous.Bind("UI", "SocialShortcut", key).Value;
            key = previous.Bind("UI", "SocialHotkey", key).Value;
            mod = ReadModifier(previous, "UI", mod);
            lang = previous.Bind("UI", "Language", lang).Value;
            if (path == config.ConfigFilePath)
            {
                legacyAllowSworn = previous.Bind(SimulationSection, "AllowPlayerSwornProposals", legacyAllowSworn).Value;
                legacyAllowRomance = previous.Bind(SimulationSection, "AllowPlayerRomanceProposals", legacyAllowRomance).Value;
                legacyShowBanners = previous.Bind(SimulationSection, "ShowNpcMilestoneNotifications", legacyShowBanners).Value;
            }
        }
        if (key == KeyCode.J && mod == ShortcutModifier.Alt)
            key = KeyCode.U;

        // Check which target keys already exist before Bind() creates them so one-time
        // section migration preserves each entry's true DefaultValue.
        var cfgPath = config.ConfigFilePath;
        var hasHotkey = HasCfgEntry(cfgPath, InterfaceSection, "SocialHotkey");
        var hasModifier = HasCfgEntry(cfgPath, InterfaceSection, "SocialModifier");
        var hasLanguage = HasCfgEntry(cfgPath, InterfaceSection, "SocialLanguage");
        var hasAllowSworn = HasCfgEntry(cfgPath, ProposalsSection, "AllowPlayerSwornProposals");
        var hasAllowRomance = HasCfgEntry(cfgPath, ProposalsSection, "AllowPlayerRomanceProposals");
        var hasShowBanners = HasCfgEntry(cfgPath, InterfaceSection, "ShowNpcMilestoneNotifications");

        if (hasLanguage && File.Exists(cfgPath))
        {
            var current = new ConfigFile(cfgPath, false) { SaveOnConfigSet = false };
            lang = (LanguageChoice)Math.Clamp(current.Bind(InterfaceSection, "SocialLanguage", 0).Value, 0, 6);
        }

        var resolvedLang = lang == LanguageChoice.Auto ? SocialLanguage.GameLanguage() : lang;
        var text = new SocialLanguage(resolvedLang);
        string Desc(string configKey) => text.Text($"config.{configKey}");

        ConfigEntry<int> BindSimulation(string name, int initial, int min, int max) =>
            config.Bind(SimulationSection, name, initial,
                new ConfigDescription(Desc(name), new AcceptableValueRange<int>(min, max), "live"));

        ConfigEntry<bool> BindToggle(string section, string name, bool initial) =>
            config.Bind(section, name, initial, new ConfigDescription(Desc(name), null, "live"));

        // Bind in F10 tab display order: Simulation (6 numeric items = 1 full page),
        // Proposals (2 player-prompt toggles), Interface (language + modifier + milestone banners),
        // and Hotkeys (TKManager auto-groups all KeyCode entries last).
        var interactions = BindSimulation("InteractionsPerHeroPerYear", defaults.InteractionsPerHeroPerYear, 6, 30);
        var interval = BindSimulation("SocialIntervalDays", defaults.SocialIntervalDays, 3, 30);
        var sworn = BindSimulation("MaxSwornSiblings", defaults.MaxSwornSiblings, 1, 10);
        var gap = BindSimulation("MaxRomanceAgeGap", defaults.MaxRomanceAgeGap, 5, 50);
        var decay = BindSimulation("AnnualDecayRatePercent", defaults.AnnualDecayRatePercent, 0, 20);
        var conflict = BindSimulation("ConflictLevel", 2, 0, 3);

        var allowSworn = BindToggle(ProposalsSection, "AllowPlayerSwornProposals", defaults.AllowPlayerSwornProposals);
        var allowRomance = BindToggle(ProposalsSection, "AllowPlayerRomanceProposals", defaults.AllowPlayerRomanceProposals);

        // Expose language as int (0..6) because TKManager renders non-KeyCode enums read-only ("Edit in file").
        var language = config.Bind(InterfaceSection, "SocialLanguage", 0,
            new ConfigDescription(Desc("SocialLanguage"), new AcceptableValueRange<int>(0, 6), "live"));
        var modifier = config.Bind(InterfaceSection, "SocialModifier", (int)ShortcutModifier.Alt,
            new ConfigDescription(Desc("SocialModifier"), new AcceptableValueRange<int>(0, 3), "live"));
        var showBanners = BindToggle(InterfaceSection, "ShowNpcMilestoneNotifications", defaults.ShowNpcMilestoneNotifications);
        var shortcut = config.Bind(InterfaceSection, "SocialHotkey", KeyCode.U,
            new ConfigDescription(Desc("SocialHotkey"), null, "live"));

        if (!hasHotkey && key != KeyCode.U) shortcut.Value = key;
        if (!hasModifier && mod != ShortcutModifier.Alt) modifier.Value = (int)mod;
        if (!hasLanguage && lang != LanguageChoice.Auto) language.Value = (int)lang;
        if (!hasAllowSworn && legacyAllowSworn != defaults.AllowPlayerSwornProposals) allowSworn.Value = legacyAllowSworn;
        if (!hasAllowRomance && legacyAllowRomance != defaults.AllowPlayerRomanceProposals) allowRomance.Value = legacyAllowRomance;
        if (!hasShowBanners && legacyShowBanners != defaults.ShowNpcMilestoneNotifications) showBanners.Value = legacyShowBanners;

        var bound = new SocialConfig(config, applySettings, onLanguageChanged, shortcut, modifier, language,
            interactions, interval, sworn, gap, decay, conflict,
            allowSworn, allowRomance, showBanners);
        bound.Apply();
        return bound;
    }

    private static ShortcutModifier ReadModifier(ConfigFile source, string section, ShortcutModifier fallback)
    {
        var raw = source.Bind(section, "SocialModifier", fallback.ToString()).Value?.Trim();
        if (string.IsNullOrEmpty(raw))
            return fallback;
        if (int.TryParse(raw, out var numeric) && numeric is >= 0 and <= 3)
            return (ShortcutModifier)numeric;
        return Enum.TryParse<ShortcutModifier>(raw, ignoreCase: true, out var parsed) ? parsed : fallback;
    }

    private static bool HasCfgEntry(string path, string section, string key)
    {
        if (!File.Exists(path)) return false;
        var currentSection = "";
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            if (line[0] == '[' && line[^1] == ']')
            {
                currentSection = line[1..^1].Trim();
                continue;
            }
            var eq = line.IndexOf('=');
            if (eq > 0 && string.Equals(currentSection, section, StringComparison.OrdinalIgnoreCase)
                && string.Equals(line[..eq].Trim(), key, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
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
        var section = args.ChangedSetting.Definition.Section;
        var key = args.ChangedSetting.Definition.Key;
        if (section is SimulationSection or ProposalsSection || key == "ShowNpcMilestoneNotifications")
            Apply();
        if (key == "SocialLanguage")
            onLanguageChanged?.Invoke(Language);
    }

    private void Apply() => applySettings(new SocialSettings(
        interactions.Value, interval.Value, sworn.Value, gap.Value, decay.Value,
        conflict.Value switch { 0 => "NONE", 1 => "LOW", 3 => "HIGH", _ => "NORMAL" },
        allowPlayerSwornProposals.Value, allowPlayerRomanceProposals.Value, showNpcMilestoneNotifications.Value));
}
