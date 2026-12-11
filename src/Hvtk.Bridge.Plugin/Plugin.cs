using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hvtk.Bridge.Game;

[BepInPlugin(Id, "HVTK Hero Social Bridge", "0.1.0")]
[BepInDependency("paulgao.tkuikit")]
public sealed class Plugin : BasePlugin
{
    private const string Id = "io.github.hvtklab.hero-social-bridge";
    private const string SupportedGameHash = "862f9bcd62ae301e035e7df8e2a14935";
    private static Plugin? instance;

    private readonly HashSet<(IntPtr Pointer, GameDate Date, int Side)> reportedBattles = new();
    private ConfigEntry<string> scenario = null!;
    private ConfigEntry<string> branch = null!;
    private ConfigEntry<KeyCode> socialShortcut = null!;
    private ConfigEntry<ShortcutModifier> socialModifier = null!;
    private BridgeConnection? connection;
    private Task<GameMetadata>? loadingMetadata;
    private GameWorld? game;
    private WorldSession? session;
    private GameDate? observedDate;
    private GameDate? sentDate;
    private IntPtr playerPointer;
    private string? playerId;
    private object? popup;
    private SocialWindow? socialWindow;
    private IReadOnlyList<(HeroRef Hero, bool InPlayerCircle)> socialRoster = Array.Empty<(HeroRef, bool)>();
    private SnapshotCapture? capture;
    private long nextFrame;
    private bool frameSeen;
    private string? startupWait;
    private string? previousFrameError;

    public override void Load()
    {
        if (!Config.Bind("Bridge", "Enabled", true, "Connect this game to the local Hero AI server.").Value)
            return;
        var hashPath = Path.Combine(Paths.BepInExRootPath, "interop", "assembly-hash.txt");
        if (!File.Exists(hashPath) || File.ReadAllText(hashPath).Trim() != SupportedGameHash)
        {
            Log.LogWarning("The installed game interop version has no verified Social Bridge bindings.");
            return;
        }
        var port = Config.Bind("Bridge", "Port", 18420, "Local Hero AI server port.").Value;
        scenario = Config.Bind("Campaign", "ScenarioId", "", "Use the game's scenario ID by default.");
        branch = Config.Bind("Campaign", "BranchId", "", "Optional identifier for otherwise identical campaigns.");
        socialShortcut = Config.Bind("UI", "SocialShortcut", KeyCode.J, "Main key for the in-game social journal. Set to None to disable it.");
        socialModifier = Config.Bind("UI", "SocialModifier", ShortcutModifier.Alt, "Modifier for the social journal shortcut. Set to None to use only the main key.");
        connection = new BridgeConnection(port, message => Log.LogInfo(message));
        loadingMetadata = Task.Run(() => GameMetadata.Read(Paths.GameRootPath, message => Log.LogWarning(message)));
        instance = this;

        var harmony = new Harmony(Id);
        Patch(typeof(EventSystem), "Update", Type.EmptyTypes, nameof(FramePostfix));
        Patch(typeof(Wa_Controller), nameof(Wa_Controller.EndWar), new[] { typeof(int) }, nameof(EndWarPrefix), prefix: true);
        Patch(typeof(Wa_BattleFieldCtrl), nameof(Wa_BattleFieldCtrl.SetEndWarInfo), BattleArguments, nameof(BattleEndPostfix));
        Patch(typeof(Wa_BattleFieldRoundCtrl), nameof(Wa_BattleFieldRoundCtrl.SetEndWarInfo), BattleArguments, nameof(BattleEndPostfix));
        Patch(typeof(PFGMMOAKHML), nameof(PFGMMOAKHML.EEHOLPAEBDE), new[] { typeof(int) }, nameof(LoadPostfix));

        void Patch(Type type, string method, Type[] args, string hook, bool prefix = false)
        {
            var original = AccessTools.Method(type, method, args);
            if (original == null)
            {
                Log.LogWarning($"Social Bridge hook unavailable: {type.Name}.{method}");
                return;
            }
            var callback = new HarmonyMethod(typeof(Plugin), hook);
            harmony.Patch(original, prefix: prefix ? callback : null, postfix: prefix ? null : callback);
            if (hook is nameof(FramePostfix) or nameof(LoadPostfix))
                Log.LogInfo($"Social Bridge hook installed: {type.Name}.{method}");
        }
    }

    private static readonly Type[] BattleArguments = { typeof(BKEDHFGELMK), typeof(int) };

    public override bool Unload()
    {
        instance = null;
        new Harmony(Id).UnpatchSelf();
        LeaveWorld();
        connection?.Dispose();
        return true;
    }

    private static void FramePostfix() => instance?.Frame();
    private static void LoadPostfix(bool __result)
    {
        if (!__result || instance is not { } plugin)
            return;
        plugin.Log.LogInfo("Social Bridge save loaded; waiting for EventSystem.Update.");
        plugin.frameSeen = false;
        plugin.startupWait = null;
        plugin.LeaveWorld();
    }

    private void Frame()
    {
        if (!frameSeen)
        {
            frameSeen = true;
            Log.LogInfo("Social Bridge Frame reached from EventSystem.Update.");
        }
        var now = Environment.TickCount64;
        var toggleSocial = session != null && socialShortcut.Value != KeyCode.None &&
            Input.GetKeyDown(socialShortcut.Value) && SocialModifierHeld();
        if (now < nextFrame && !toggleSocial)
            return;
        nextFrame = now + (capture == null ? 100 : 1);
        var stage = "loading game metadata";
        try
        {
            if (game == null)
            {
                if (loadingMetadata?.IsCompletedSuccessfully != true)
                {
                    var status = loadingMetadata?.Exception?.GetBaseException().Message
                        ?? loadingMetadata?.Status.ToString() ?? "not started";
                    ReportStartupWait($"game metadata ({status})");
                    return;
                }
                game = new GameWorld(loadingMetadata.GetAwaiter().GetResult());
            }
            stage = "checking the player";
            var player = GameWorld.Player;
            if (player == null)
            {
                WaitForWorld("player (GameWorld.Player)");
                return;
            }
            stage = "reading the game date";
            var date = GameWorld.Date();
            if (date == null)
            {
                WaitForWorld("valid game date");
                return;
            }
            stage = "checking the player's state";
            if (player.AMPFPDCFKML == null)
            {
                WaitForWorld("player state (AMPFPDCFKML)");
                return;
            }
            stage = "checking the hero roster";
            if (OOAOLFDEOIM.DBFAOPOHEEP == null)
            {
                WaitForWorld("hero roster (DBFAOPOHEEP)");
                return;
            }
            if (session == null || player.Pointer != playerPointer || player.GNBJMIDPNMF != playerId ||
                (observedDate != null && date.GameDay < observedDate.GameDay))
            {
                stage = "clearing the previous world";
                LeaveWorld();
                stage = "reading the campaign identity";
                var campaign = game.Campaign(player, scenario.Value, branch.Value, out var missingIdentity);
                if (campaign == null)
                {
                    ReportStartupWait(missingIdentity);
                    nextFrame = now + 1_000;
                    return;
                }

                playerId = campaign.PlayerId;
                playerPointer = player.Pointer;
                stage = "reading the roster IDs";
                var ids = GameWorld.RosterIds();
                stage = "discovering native bonds";
                game.BindBonds(ids);
                stage = "entering the world";
                session = connection!.EnterWorld(campaign, date, new HeroRef(playerId, campaign.PlayerName, GameWorld.Faction(player)));
                startupWait = null;
                Log.LogInfo($"Social Bridge EnterWorld completed for {date.Year}-{date.Month:D2}-{date.Day:D2}; campaign sync queued.");
                capture = new SnapshotCapture(date, ids);
            }

            stage = "processing the active world";
            if (observedDate != date)
                reportedBattles.RemoveWhere(battle => battle.Date.GameDay < date.GameDay - 1);
            observedDate = date;
            CollectSnapshot(date, player);
            if (GameWorld.CanShowSocialUi())
            {
                if (socialWindow?.Update() == false)
                    socialWindow = null;
                ApplyPending(session, player, date);
                if (toggleSocial)
                    ToggleSocialWindow(session);
            }
            else
                CloseSocialWindow();
            previousFrameError = null;
        }
        catch (Exception ex)
        {
            var error = $"{stage}: {ex.Message}";
            if (previousFrameError != error)
                Log.LogWarning($"Social Bridge game update failed while {error}");
            previousFrameError = error;
        }
    }

    private void WaitForWorld(string reason)
    {
        if (session != null)
            LeaveWorld();
        ReportStartupWait(reason);
    }

    private void ReportStartupWait(string reason)
    {
        if (startupWait != reason)
            Log.LogInfo($"Social Bridge Frame waiting for {reason}.");
        startupWait = reason;
    }

    private void CollectSnapshot(GameDate date, COAEICEFHJA player)
    {
        if (sentDate == date)
            return;
        if (capture?.Date != date)
            capture = new SnapshotCapture(date, GameWorld.RosterIds());

        var current = capture;
        var playerFaction = GameWorld.Faction(player);
        var end = Math.Min(current.Index + 48, current.Ids.Count);
        while (current.Index < end)
        {
            var id = current.Ids[current.Index++];
            if (game!.Snapshot(id, playerId!) is { } snapshot)
            {
                current.Heroes.Add(snapshot);
                if (id != playerId)
                    current.SocialRoster.Add((new HeroRef(id, snapshot.Name, snapshot.FactionId),
                        GameWorld.IsInPlayerCircle(snapshot, playerFaction)));
            }
        }
        if (current.Index != current.Ids.Count)
            return;
        if (current.Heroes.Count > 0 && session!.Enqueue(new DayTick(date, current.Heroes)))
        {
            sentDate = date;
            socialRoster = current.SocialRoster;
        }
        capture = null;
        if (sentDate != date)
            nextFrame = Environment.TickCount64 + 1_000;
    }

    private sealed class SnapshotCapture
    {
        public SnapshotCapture(GameDate date, List<string> ids) { Date = date; Ids = ids; }
        public GameDate Date { get; }
        public List<string> Ids { get; }
        public List<HeroSnapshot> Heroes { get; } = new();
        public List<(HeroRef Hero, bool InPlayerCircle)> SocialRoster { get; } = new();
        public int Index { get; set; }
    }

    private void LeaveWorld()
    {
        CloseSocialWindow();
        ClosePopup();
        connection?.LeaveWorld();
        session = null;
        observedDate = null;
        sentDate = null;
        capture = null;
        socialRoster = Array.Empty<(HeroRef, bool)>();
        reportedBattles.Clear();
    }

    private void ToggleSocialWindow(WorldSession world)
    {
        if (socialWindow != null)
            CloseSocialWindow();
        else if (ChoiceWindow.Current == null && socialRoster.Count != 0 && playerId is { } currentPlayerId)
            socialWindow = new SocialWindow(
                socialRoster,
                currentPlayerId,
                (hero, ids, ct) => connection!.ReadJournal(world, hero, ct, ids),
                hero => GameWorld.FindHero(hero) is { AMPFPDCFKML: not null } npc
                    ? NativeMetrics.Read(npc, currentPlayerId)
                    : null);
    }

    private bool SocialModifierHeld() => socialModifier.Value switch
    {
        ShortcutModifier.None => true,
        ShortcutModifier.Alt => Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt),
        ShortcutModifier.Control => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
        ShortcutModifier.Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
        _ => false,
    };

    private enum ShortcutModifier { None, Alt, Control, Shift }

    private void CloseSocialWindow()
    {
        socialWindow?.Close();
        socialWindow = null;
    }

    private static void EndWarPrefix(int __0) => instance?.ReportBattle(Wa_Controller.m_warInfo, __0);
    private static void BattleEndPostfix(BKEDHFGELMK __0, int __1) => instance?.ReportBattle(__0, __1);

    private void ReportBattle(BKEDHFGELMK? battle, int winner)
    {
        try
        {
            if (session == null || battle?.OPOIPLDFIGC is not { } sides ||
                battle.Pointer == IntPtr.Zero || winner < 0 || winner >= sides.Length || GameWorld.Date() is not { } date)
                return;
            if (GameWorld.Player?.Pointer != playerPointer || (observedDate != null && date.GameDay < observedDate.GameDay))
                return;
            var city = battle.OMPCBHNDCGN;
            for (var side = 0; side < sides.Length; side++)
            {
                var roster = sides[side];
                if (roster == null || roster.Count < 2)
                    continue;
                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < roster.Count; i++)
                    if (GameWorld.Eligible(roster[i]) && !string.IsNullOrWhiteSpace(roster[i].GNBJMIDPNMF))
                        ids.Add(roster[i].GNBJMIDPNMF);
                if (ids.Count < 2 || !reportedBattles.Add((battle.Pointer, date, side)))
                    continue;
                if (!session.Enqueue(new BattleEnded(date, city?.GNBJMIDPNMF, city?.JMJGHPPALCM(false) ?? "Battlefield",
                        side == winner, ids.OrderBy(id => id, StringComparer.Ordinal).ToArray())))
                    Log.LogWarning("Social Bridge outbox full. A battle event was dropped.");
            }
        }
        catch (Exception ex)
        {
            Log.LogWarning($"Social Bridge battle capture failed: {ex.Message}");
        }
    }

    private void ApplyPending(WorldSession world, COAEICEFHJA player, GameDate date)
    {
        if (popup != null && ChoiceWindow.Current != popup)
            popup = null;
        var remaining = 4;
        foreach (var command in world.PendingCommands())
        {
            try
            {
                if (command is PromptPlayerChoice choice)
                {
                    if (ChoiceWindow.Current == null)
                        OpenPopup(world, choice);
                    continue;
                }
                if (command is UnknownCommand unknown)
                {
                    world.UnavailableCommand(command.CommandId);
                    Log.LogWarning($"Social Bridge received an unsupported command: {unknown.Type}");
                    continue;
                }
                var applied = command switch
                {
                    AdjustRelationMetrics adjust => ApplyMetrics(adjust, player.GNBJMIDPNMF),
                    SetRelation relation => ApplyRelation(relation),
                    ShowNotification notice => Notify(notice),
                    _ => false,
                };
                if (!applied)
                    continue;
                world.AppliedCommand(command.CommandId, date.GameDay);
            }
            catch (Exception ex)
            {
                world.UnavailableCommand(command.CommandId);
                Log.LogWarning($"Social command {command.CommandId} needs attention: {ex.Message}");
            }
            if (--remaining == 0)
                break;
        }
    }

    private static bool ApplyMetrics(AdjustRelationMetrics command, string player)
    {
        var partner = command.Pair.HeroA == player ? command.Pair.HeroB : command.Pair.HeroA;
        if (command.Pair.HeroA != player && command.Pair.HeroB != player)
            throw new InvalidOperationException("Native metric commands require a player–NPC pair.");
        var npc = GameWorld.FindHero(partner);
        if (npc?.AMPFPDCFKML == null)
            return false;
        NativeMetrics.Apply(npc, player, command.Delta);
        return true;
    }

    private bool ApplyRelation(SetRelation command)
    {
        if (command.RelationType is not (HeroRelationType.SWORN_SIBLING or HeroRelationType.SPOUSE))
            return true;
        var first = GameWorld.FindHero(command.Pair.HeroA);
        var second = GameWorld.FindHero(command.Pair.HeroB);
        if (first?.AMPFPDCFKML == null || second?.AMPFPDCFKML == null)
            return false;
        if (!game!.ApplyBond(first, second, command.RelationType))
            throw new InvalidOperationException($"Persistent {command.RelationType} bindings could not be verified.");
        return true;
    }

    private static bool Notify(ShowNotification notice)
    {
        JGPEBEJLCDM.JHHJANLFFIO($"{Render(notice.Title)}\n{Render(notice.Message)}", 4.5f, false, false, false);
        return true;
    }

    private void OpenPopup(WorldSession world, PromptPlayerChoice choice)
    {
        if (choice.Choices.Count == 0)
            throw new InvalidOperationException("The social prompt has no choices.");
        popup = ChoiceWindow.Open(Render(choice.Title), Render(choice.Description), choice.Choices.Count);
        for (var i = 0; i < choice.Choices.Count; i++)
        {
            var index = i;
            ChoiceWindow.AddButton(popup, Render(choice.Choices[i]), i, () =>
            {
                if (session == world && GameWorld.Date() is { } date && world.Enqueue(new PlayerDecision(choice.CommandId, index, date)))
                    ClosePopup();
            });
        }
    }

    private void ClosePopup()
    {
        if (popup != null && ChoiceWindow.Current == popup)
            ChoiceWindow.Close(popup);
        popup = null;
    }

    private static string Render(LocalizedText text)
    {
        if (!string.IsNullOrWhiteSpace(text.FallbackText))
            return text.FallbackText;
        var args = text.Params.Values.Select(value => value.Value ?? value.FallbackName ?? value.HeroId ?? value.CityId ?? value.FactionId);
        var label = text.TemplateKey.Split('.').Last().Replace('_', ' ');
        var details = string.Join(", ", args.Where(value => !string.IsNullOrWhiteSpace(value)));
        return details.Length == 0 ? label : $"{label} · {details}";
    }
}
