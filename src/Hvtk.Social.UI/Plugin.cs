using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Hvtk.Bridge;
using Hvtk.Bridge.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using BridgePlugin = Hvtk.Bridge.Game.Plugin;

namespace Hvtk.Social.UI;

[BepInPlugin(Id, "HVTK Social UI", "0.2.0")]
[BepInDependency(BridgePlugin.Id)]
[BepInDependency("paulgao.tkuikit")]
public sealed class Plugin : BasePlugin
{
    private const string Id = "io.github.hvtklab.hero-social-ui";
    private static Plugin? instance;
    private ConfigEntry<KeyCode> shortcut = null!;
    private ConfigEntry<ShortcutModifier> modifier = null!;
    private ConfigEntry<LanguageChoice> languageChoice = null!;
    private ConfigEntry<int> interactionsPerHeroPerYear = null!;
    private ConfigEntry<int> socialIntervalDays = null!;
    private ConfigEntry<int> maxSwornSiblings = null!;
    private ConfigEntry<int> maxRomanceAgeGap = null!;
    private ConfigEntry<int> annualDecayRatePercent = null!;
    private ConfigEntry<ConflictLevelChoice> conflictLevel = null!;
    private bool settingsDirty;
    private bool settingsSyncInFlight;
    private SocialSession? settingsSyncedSession;
    private LanguageChoice currentLanguage;
    private SocialLanguage language = null!;
    private SocialSession? session;
    private SocialWindow? window;
    private object? popup;
    private object? managerWindow;
    private long nextPromptCheck;
    private string? lastError;

    public override void Load()
    {
        // Read previous settings without registering an obsolete second key in TKManager.
        var key = KeyCode.U;
        var mod = ShortcutModifier.Alt;
        foreach (var path in new[] { Path.Combine(Paths.ConfigPath, BridgePlugin.Id + ".cfg"), Config.ConfigFilePath })
        {
            if (!File.Exists(path)) continue;
            var previous = new ConfigFile(path, false) { SaveOnConfigSet = false };
            key = previous.Bind("UI", "SocialShortcut", key).Value;
            mod = previous.Bind("UI", "SocialModifier", mod).Value;
        }
        if (key == KeyCode.J && mod == ShortcutModifier.Alt)
            key = KeyCode.U;

        shortcut = Config.Bind("UI", "SocialHotkey", key, "Main key for the social window. None disables the shortcut.");
        modifier = Config.Bind("UI", "SocialModifier", mod, "Modifier for the social window. None uses the main key alone.");
        languageChoice = Config.Bind("UI", "Language", LanguageChoice.Auto, "Auto follows the game's language. Select Vietnamese for the ToMeoCam translation.");

        interactionsPerHeroPerYear = Config.Bind("Simulation", "InteractionsPerHeroPerYear", 15,
            new ConfigDescription("Average weekly social interactions per hero per year (higher = livelier journal).",
                new AcceptableValueRange<int>(6, 30)));
        socialIntervalDays = Config.Bind("Simulation", "SocialIntervalDays", 7,
            new ConfigDescription("In-game days between background social simulation ticks.",
                new AcceptableValueRange<int>(3, 30)));
        maxSwornSiblings = Config.Bind("Simulation", "MaxSwornSiblings", 3,
            new ConfigDescription("Maximum sworn siblings allowed for NPCs and proposals.",
                new AcceptableValueRange<int>(1, 10)));
        maxRomanceAgeGap = Config.Bind("Simulation", "MaxRomanceAgeGap", 15,
            new ConfigDescription("Maximum age difference allowed for romance and marriage events.",
                new AcceptableValueRange<int>(5, 50)));
        annualDecayRatePercent = Config.Bind("Simulation", "AnnualDecayRatePercent", 5,
            new ConfigDescription("Annual affinity decay percent after 1 year without interaction (0 disables decay).",
                new AcceptableValueRange<int>(0, 20)));
        conflictLevel = Config.Bind("Simulation", "ConflictLevel", ConflictLevelChoice.Normal,
            "Frequency of arguments and social conflicts (Low = 0.5x, Normal = 1.0x, High = 1.5x).");
        Config.SettingChanged += (_, args) =>
        {
            if (args.ChangedSetting.Definition.Section == "Simulation")
                settingsDirty = true;
        };

        var update = AccessTools.Method(typeof(EventSystem), "Update", Type.EmptyTypes);
        if (update == null)
        {
            Log.LogWarning("Social UI hook unavailable: EventSystem.Update");
            return;
        }
        instance = this;
        try
        {
            // TKUIKit references the game runtime directly. Resolve its public API at load time.
            var register = Type.GetType("TKUIKit.Options, TKUIKit")?.GetMethod("Register", new[] { typeof(string), typeof(Action) });
            if (register == null)
                throw new MissingMethodException("TKUIKit.Options", "Register");
            register.Invoke(null, new object[] { Id, (Action)RequestOpen });
            Log.LogInfo("Social UI registered with TKManager");
        }
        catch (Exception ex)
        {
            Log.LogWarning($"TKManager Open unavailable: {ex.Message}");
        }
        new Harmony(Id).Patch(update, postfix: new HarmonyMethod(typeof(Plugin), nameof(FramePostfix)) { after = new[] { BridgePlugin.Id } });
        Log.LogInfo("Social UI hook installed: EventSystem.Update");
    }

    public override bool Unload()
    {
        instance = null;
        new Harmony(Id).UnpatchSelf();
        CloseWindows();
        return true;
    }

    private static void RequestOpen()
    {
        // TKManager invokes Open while its own window is still current.
        if (instance != null && ChoiceWindow.Current is { } current && current != instance.popup)
            instance.managerWindow = current;
    }

    private static void FramePostfix() => instance?.Frame();

    private void Frame()
    {
        try
        {
            var manager = managerWindow;
            managerWindow = null;
            var active = BridgePlugin.ActiveSocialSession;
            var canPresent = active?.CanPresent == true;
            if (active != session || !canPresent)
            {
                CloseWindows();
                session = active;
                settingsSyncedSession = null;
                nextPromptCheck = 0;
            }
            if (active == null || !canPresent)
                return;

            if (active.ConnectionState == BridgeConnectionState.Connected &&
                (settingsSyncedSession != active || settingsDirty) &&
                !settingsSyncInFlight)
            {
                _ = SyncSettingsAsync(active, BuildSocialSettings());
            }

            if (window?.Update() == false)
                window = null;
            var now = Environment.TickCount64;
            if (now >= nextPromptCheck && ChoiceWindow.Current == null)
            {
                nextPromptCheck = now + 100;
                if (active.PendingChoice() is { } choice)
                    OpenPopup(active, choice);
            }

            var toggle = shortcut.Value != KeyCode.None && Input.GetKeyDown(shortcut.Value) && ModifierHeld();
            if (toggle && window != null)
            {
                window.Close();
                window = null;
            }
            else if (window == null && active.Roster.Count > 0 &&
                     (manager != null ? ChoiceWindow.Current == manager : toggle && ChoiceWindow.Current == null))
            {
                ResolveLanguage();
                window = new SocialWindow(active.Roster, active.PlayerId, active.ReadJournal, active.ReadMetrics,
                    () => active.ConnectionState, language, LanguageLabel, CycleLanguage);
            }
            lastError = null;
        }
        catch (Exception ex)
        {
            if (lastError != ex.Message)
                Log.LogWarning($"Social UI update failed: {ex.Message}");
            lastError = ex.Message;
        }
    }

    private void OpenPopup(SocialSession active, PromptPlayerChoice choice)
    {
        ResolveLanguage();
        string? FindName(string id) => active.Roster.FirstOrDefault(entry => entry.Hero.HeroId == id).Hero?.Name;
        popup = ChoiceWindow.Open(language.RenderPrompt(choice.Title, FindName), language.RenderPrompt(choice.Description, FindName), choice.Choices.Count);
        for (var i = 0; i < choice.Choices.Count; i++)
        {
            var index = i;
            ChoiceWindow.AddButton(popup, language.RenderPrompt(choice.Choices[i], FindName), i, () =>
            {
                if (active.SubmitChoice(choice, index))
                    ClosePopup();
            });
        }
    }

    private void ResolveLanguage()
    {
        var selected = languageChoice.Value == LanguageChoice.Auto ? SocialLanguage.GameLanguage() : languageChoice.Value;
        if (language != null && selected == currentLanguage)
            return;
        currentLanguage = selected;
        language = new SocialLanguage(selected);
        Log.LogInfo($"Social UI language: {language.Code} ({languageChoice.Value})");
    }

    private string LanguageLabel() => languageChoice.Value == LanguageChoice.Auto
        ? $"{language.Text("auto")} · {SocialLanguage.ChoiceLabel(currentLanguage)}"
        : SocialLanguage.ChoiceLabel(currentLanguage);

    private void CycleLanguage()
    {
        var choices = Enum.GetValues<LanguageChoice>();
        languageChoice.Value = choices[(Array.IndexOf(choices, languageChoice.Value) + 1) % choices.Length];
        ResolveLanguage();
        window?.ChangeLanguage(language);
    }

    private void CloseWindows()
    {
        window?.Close();
        window = null;
        ClosePopup();
    }

    private void ClosePopup()
    {
        if (popup != null && ChoiceWindow.Current == popup)
            ChoiceWindow.Close(popup);
        popup = null;
    }

    private SocialSettings BuildSocialSettings() => new(
        InteractionsPerHeroPerYear: interactionsPerHeroPerYear.Value,
        SocialIntervalDays: socialIntervalDays.Value,
        MaxSwornSiblings: maxSwornSiblings.Value,
        MaxRomanceAgeGap: maxRomanceAgeGap.Value,
        AnnualDecayRatePercent: annualDecayRatePercent.Value,
        ConflictLevel: conflictLevel.Value switch
        {
            ConflictLevelChoice.Low => "LOW",
            ConflictLevelChoice.High => "HIGH",
            _ => "NORMAL",
        });

    private async Task SyncSettingsAsync(SocialSession target, SocialSettings settings)
    {
        settingsSyncInFlight = true;
        settingsDirty = false;
        try
        {
            await target.UpdateSettings(settings, CancellationToken.None).ConfigureAwait(false);
            settingsSyncedSession = target;
        }
        catch (Exception ex)
        {
            settingsDirty = true;
            Log.LogWarning($"Social UI settings sync failed: {ex.Message}");
        }
        finally
        {
            settingsSyncInFlight = false;
        }
    }

    private enum ConflictLevelChoice
    {
        Low,
        Normal,
        High,
    }

    private bool ModifierHeld() => modifier.Value switch
    {
        ShortcutModifier.None => true,
        ShortcutModifier.Alt => Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt),
        ShortcutModifier.Control => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
        ShortcutModifier.Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
        _ => false,
    };

    private enum ShortcutModifier { None, Alt, Control, Shift }
}
