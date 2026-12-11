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

[BepInPlugin(Id, "HVTK Social UI", "0.1.0")]
[BepInDependency(BridgePlugin.Id)]
[BepInDependency("paulgao.tkuikit")]
public sealed class Plugin : BasePlugin
{
    private const string Id = "io.github.hvtklab.hero-social-ui";
    private static Plugin? instance;
    private ConfigEntry<KeyCode> shortcut = null!;
    private ConfigEntry<ShortcutModifier> modifier = null!;
    private SocialSession? session;
    private SocialWindow? window;
    private object? popup;
    private long nextPromptCheck;
    private string? lastError;

    public override void Load()
    {
        // Seed missing settings once using the old Bridge config, if present.
        var legacyKey = KeyCode.J;
        var legacyModifier = ShortcutModifier.Alt;
        var legacyPath = Path.Combine(Paths.ConfigPath, BridgePlugin.Id + ".cfg");
        if (File.Exists(legacyPath))
        {
            var legacy = new ConfigFile(legacyPath, false) { SaveOnConfigSet = false };
            legacyKey = legacy.Bind("UI", "SocialShortcut", legacyKey).Value;
            legacyModifier = legacy.Bind("UI", "SocialModifier", legacyModifier).Value;
        }
        shortcut = Config.Bind("UI", "SocialShortcut", legacyKey, "Main key for the social window. None disables the shortcut.");
        modifier = Config.Bind("UI", "SocialModifier", legacyModifier, "Modifier for the social window. None uses the main key alone.");

        var update = AccessTools.Method(typeof(EventSystem), "Update", Type.EmptyTypes);
        if (update == null)
        {
            Log.LogWarning("Social UI hook unavailable: EventSystem.Update");
            return;
        }
        instance = this;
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

    private static void FramePostfix() => instance?.Frame();

    private void Frame()
    {
        try
        {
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
            var now = Environment.TickCount64;
            if (now >= nextPromptCheck && ChoiceWindow.Current == null)
            {
                nextPromptCheck = now + 100;
                if (active.PendingChoice() is { } choice)
                    OpenPopup(active, choice);
            }

            if (shortcut.Value != KeyCode.None && Input.GetKeyDown(shortcut.Value) && ModifierHeld())
            {
                if (window != null)
                {
                    window.Close();
                    window = null;
                }
                else if (ChoiceWindow.Current == null && active.Roster.Count > 0)
                    window = new SocialWindow(active.Roster, active.PlayerId, active.ReadJournal, active.ReadMetrics);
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
        popup = ChoiceWindow.Open(SocialSession.Render(choice.Title), SocialSession.Render(choice.Description), choice.Choices.Count);
        for (var i = 0; i < choice.Choices.Count; i++)
        {
            var index = i;
            ChoiceWindow.AddButton(popup, SocialSession.Render(choice.Choices[i]), i, () =>
            {
                if (active.SubmitChoice(choice, index))
                    ClosePopup();
            });
        }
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
