using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Config;
using Hvtk.Social.UI.Localization;
using Hvtk.Social.UI.Windows;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using SocialSession = Hvtk.Bridge.Game.Lifecycle.SocialSession;
using UnityEngine;
using UnityEngine.EventSystems;
using BridgePlugin = Hvtk.Bridge.Game.Plugin;
using SidecarHostPlugin = Hvtk.Sidecar.Host.Plugin;

namespace Hvtk.Social.UI;

[BepInPlugin(Id, "HVTK Hero Social Bridge", BridgeBuild.Version)]
[BepInDependency("paulgao.tkuikit")]
public sealed class Plugin : BasePlugin
{
    public const string Id = BridgePlugin.Id;
    private const string LegacyUiConfigId = "io.github.hvtklab.hero-social-ui";
    private const string UiHarmonyId = LegacyUiConfigId;
    private static Plugin? instance;
    private readonly SidecarHostPlugin sidecar = new();
    private readonly BridgePlugin bridge = new();
    private SocialConfig socialConfig = null!;
    private LanguageChoice currentLanguage;
    private SocialLanguage language = null!;
    private SocialSession? session;
    private SocialWindow? window;
    private object? popup;
    private string? popupCommandId;
    private object? managerWindow;
    private long nextPromptCheck;
    private string? lastError;

    public override void Load()
    {
        sidecar.Load(Log);
        bridge.Load(Log);
        socialConfig = SocialConfig.Bind(Config, bridge.SetSocialSettings);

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
        new Harmony(UiHarmonyId).Patch(update, postfix: new HarmonyMethod(typeof(Plugin), nameof(FramePostfix)) { after = new[] { BridgePlugin.Id } });
        Log.LogInfo("Social UI hook installed: EventSystem.Update");
    }

    public override bool Unload()
    {
        instance = null;
        new Harmony(UiHarmonyId).UnpatchSelf();
        CloseWindows();
        socialConfig?.Dispose();
        bridge.Unload();
        sidecar.Unload();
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
                nextPromptCheck = 0;
            }
            if (active == null || !canPresent)
                return;

            if (window?.Update() == false)
                window = null;
            if (popupCommandId is { } commandId && !active.HasPendingChoice(commandId))
                ClosePopup();

            var now = Environment.TickCount64;
            if (now >= nextPromptCheck && popupCommandId == null && ChoiceWindow.Current == null)
            {
                nextPromptCheck = now + 100;
                if (active.PendingChoice() is { } choice)
                    OpenPopup(active, choice);
            }

            var toggle = socialConfig.Shortcut.Value != KeyCode.None && Input.GetKeyDown(socialConfig.Shortcut.Value) && ModifierHeld();
            if (toggle && window != null)
            {
                window.Close();
                window = null;
            }
            else if (window == null && active.Roster.Count > 0 &&
                     (manager != null ? ChoiceWindow.Current == manager : toggle && ChoiceWindow.Current == null))
            {
                ResolveLanguage();
                window = new SocialWindow(active.Roster, active.PlayerId, active.ReadJournal, active.ReadCrushes,
                    active.SetCrush, active.FindCityName, () => active.ConnectionState,
                    language, LanguageLabel, CycleLanguage, active.ReferencedHeroNames, active.DeceasedHeroIds);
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
        popupCommandId = choice.CommandId;
        Log.LogInfo($"Opened social choice {choice.CommandId} ({choice.Title.TemplateKey}).");
        for (var i = 0; i < choice.Choices.Count; i++)
        {
            var index = i;
            ChoiceWindow.AddButton(popup, language.RenderPrompt(choice.Choices[i], FindName), i, () =>
            {
                if (popupCommandId != choice.CommandId)
                    return;

                if (active.SubmitChoice(choice, index))
                {
                    Log.LogInfo($"Queued social choice {choice.CommandId} ({choice.Title.TemplateKey}), option {index}.");
                    ClosePopup();
                }
                else
                {
                    Log.LogWarning($"Could not queue social choice {choice.CommandId} ({choice.Title.TemplateKey}), option {index}.");
                }
            });
        }
    }

    private void ResolveLanguage()
    {
        var selected = socialConfig.Language.Value == LanguageChoice.Auto ? SocialLanguage.GameLanguage() : socialConfig.Language.Value;
        if (language != null && selected == currentLanguage)
            return;
        currentLanguage = selected;
        language = new SocialLanguage(selected);
        Log.LogInfo($"Social UI language: {language.Code} ({socialConfig.Language.Value})");
    }

    private string LanguageLabel() => socialConfig.Language.Value == LanguageChoice.Auto
        ? $"{language.Text("auto")} · {SocialLanguage.ChoiceLabel(currentLanguage)}"
        : SocialLanguage.ChoiceLabel(currentLanguage);

    private void CycleLanguage()
    {
        var choices = Enum.GetValues<LanguageChoice>();
        socialConfig.Language.Value = choices[(Array.IndexOf(choices, socialConfig.Language.Value) + 1) % choices.Length];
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
        if (popup != null && (ChoiceWindow.Current is not { } current || current == popup))
            ChoiceWindow.Close(popup);
        popup = null;
        popupCommandId = null;
    }

    private bool ModifierHeld() => socialConfig.Modifier.Value switch
    {
        ShortcutModifier.None => true,
        ShortcutModifier.Alt => Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt),
        ShortcutModifier.Control => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
        ShortcutModifier.Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
        _ => false,
    };

}
