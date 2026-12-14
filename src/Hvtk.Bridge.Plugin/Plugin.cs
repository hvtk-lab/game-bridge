using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sync;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Hvtk.Bridge.Game.Interop;

namespace Hvtk.Bridge.Game;

[BepInPlugin(Id, "HVTK Hero Social Bridge", "1.0.0")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "io.github.hvtklab.hero-social-bridge";
    private static Plugin? instance;

    private readonly HashSet<(IntPtr Pointer, GameDate Date, int Side)> reportedBattles = new();
    private ConfigEntry<string> scenario = null!;
    private ConfigEntry<string> branch = null!;
    private BridgeConnection? connection;
    private Task<GameMetadata>? loadingMetadata;
    private WorldInterop? game;
    private WorldSession? session;
    private GameDate? observedDate;
    private GameDate? sentDate;
    private IntPtr playerPointer;
    private string? playerId;
    private SocialSession? socialSession;
    private SnapshotCapture? capture;
    private long nextFrame;
    private bool frameSeen;
    private string? startupWait;
    private string? previousFrameError;

    public override void Load()
    {
        // TKManager lists BasePlugin.Config entries. Read developer overrides separately.
        var settings = new ConfigFile(Config.ConfigFilePath, false) { SaveOnConfigSet = false };
        if (!settings.Bind("Bridge", "Enabled", true, "Connect this game to the local Hero AI server.").Value)
            return;
        if (!GameVersionInterop.IsSupported())
        {
            Log.LogWarning("The installed game interop version has no verified Social Bridge bindings.");
            return;
        }
        var port = settings.Bind("Bridge", "Port", 18420, "Local Hero AI server port.").Value;
        scenario = settings.Bind("Campaign", "ScenarioId", "", "Use the game's scenario ID by default.");
        branch = settings.Bind("Campaign", "BranchId", "", "Optional identifier for otherwise identical campaigns.");
        connection = new BridgeConnection(port, message => Log.LogInfo(message));
        BindSimulationSettings(connection);
        loadingMetadata = Task.Run(() => GameMetadata.Read(Paths.GameRootPath, message => Log.LogWarning(message)));
        instance = this;

        GameVersionInterop.Install(new Harmony(Id), Log, FramePostfix, LoadPostfix, ReportBattle);
    }

    private void BindSimulationSettings(BridgeConnection target)
    {
        ConfigEntry<int> Bind(string name, int initial, int min, int max, string description) =>
            Config.Bind("Simulation", name, initial,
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
        Config.SettingChanged += (_, args) =>
        {
            if (args.ChangedSetting.Definition.Section == "Simulation")
                Apply();
        };
    }

    public override bool Unload()
    {
        instance = null;
        GameVersionInterop.Uninstall(new Harmony(Id));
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
        if (now < nextFrame)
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
                game = new WorldInterop(loadingMetadata.GetAwaiter().GetResult());
            }
            stage = "checking the player";
            var player = WorldInterop.Player;
            if (player == null)
            {
                WaitForWorld("player (WorldInterop.Player)");
                return;
            }
            stage = "reading the game date";
            var date = WorldInterop.Date();
            if (date == null)
            {
                WaitForWorld("valid game date");
                return;
            }
            stage = "checking the player's state";
            if (!player.HasState)
            {
                WaitForWorld("player state");
                return;
            }
            stage = "checking the hero roster";
            if (!WorldInterop.HasRoster)
            {
                WaitForWorld("hero roster");
                return;
            }
            if (session == null || player.Pointer != playerPointer || player.Id != playerId ||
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
                var ids = WorldInterop.RosterIds();
                stage = "discovering native bonds";
                game.BindBonds(ids);
                stage = "entering the world";
                session = connection!.EnterWorld(campaign, date, new HeroRef(playerId, campaign.PlayerName, player.Faction));
                socialSession = new SocialSession(connection, session, playerId);
                startupWait = null;
                Log.LogInfo($"Social Bridge EnterWorld completed for {date.Year}-{date.Month:D2}-{date.Day:D2}; campaign sync queued.");
                capture = new SnapshotCapture(date, ids);
            }

            stage = "processing the active world";
            if (observedDate != date)
                reportedBattles.RemoveWhere(battle => battle.Date.GameDay < date.GameDay - 1);
            observedDate = date;
            CollectSnapshot(date, player);
            if (WorldInterop.CanShowSocialUi())
                ApplyPending(session, player, date);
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

    private void CollectSnapshot(GameDate date, PlayerHandle player)
    {
        if (sentDate == date)
            return;
        if (capture?.Date != date)
            capture = new SnapshotCapture(date, WorldInterop.RosterIds());

        var current = capture;
        var playerFaction = player.Faction;
        var end = Math.Min(current.Index + 48, current.Ids.Count);
        while (current.Index < end)
        {
            var id = current.Ids[current.Index++];
            if (game!.Heroes.Snapshot(id, playerId!) is { } snapshot)
            {
                current.Heroes.Add(snapshot);
                if (id != playerId)
                    current.SocialRoster.Add((new HeroRef(id, snapshot.Name, snapshot.FactionId),
                        HeroInterop.IsInPlayerCircle(snapshot, playerFaction)));
            }
        }
        if (current.Index != current.Ids.Count)
            return;
        if (current.Heroes.Count > 0 && session!.Enqueue(new DayTick(date, current.Heroes)))
        {
            sentDate = date;
            socialSession!.Roster = current.SocialRoster.AsReadOnly();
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
        socialSession = null;
        connection?.LeaveWorld();
        session = null;
        observedDate = null;
        sentDate = null;
        capture = null;
        reportedBattles.Clear();
    }

    public static SocialSession? ActiveSocialSession => instance?.socialSession;

    private void ReportBattle(BattleInterop? battle, int winner)
    {
        try
        {
            if (session == null || battle == null ||
                battle.Pointer == IntPtr.Zero || winner < 0 || winner >= battle.SideCount || WorldInterop.Date() is not { } date)
                return;
            if (WorldInterop.Player?.Pointer != playerPointer || (observedDate != null && date.GameDay < observedDate.GameDay))
                return;
            foreach (var (side, ids) in battle.Participants())
            {
                if (!reportedBattles.Add((battle.Pointer, date, side)))
                    continue;
                if (!session.Enqueue(new BattleEnded(date, battle.CityId, battle.CityName,
                        side == winner, ids.OrderBy(id => id, StringComparer.Ordinal).ToArray())))
                    Log.LogWarning("Social Bridge outbox full. A battle event was dropped.");
            }
        }
        catch (Exception ex)
        {
            Log.LogWarning($"Social Bridge battle capture failed: {ex.Message}");
        }
    }

    private void ApplyPending(WorldSession world, PlayerHandle player, GameDate date)
    {
        var remaining = 4;
        foreach (var command in world.PendingCommands())
        {
            try
            {
                if (command is PromptPlayerChoice prompt)
                {
                    if (prompt.Choices.Count == 0)
                        throw new InvalidOperationException("The social prompt has no choices.");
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
                    AdjustRelationMetrics adjust => ApplyMetrics(adjust, player.Id),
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
        return WorldInterop.ApplyMetrics(partner, player, command.Delta);
    }

    private bool ApplyRelation(SetRelation command)
    {
        if (command.RelationType is not (HeroRelationType.SWORN_SIBLING or HeroRelationType.SPOUSE))
            return true;
        return game!.ApplyBond(command.Pair.HeroA, command.Pair.HeroB, command.RelationType);
    }

    private static bool Notify(ShowNotification notice)
    {
        WorldInterop.ShowToast($"{Render(notice.Title)}\n{Render(notice.Message)}");
        return true;
    }

    internal static string Render(LocalizedText text)
    {
        if (!string.IsNullOrWhiteSpace(text.FallbackText))
            return text.FallbackText;
        var args = text.Params.Values.Select(value => value.Value ?? value.FallbackName ?? value.HeroId ?? value.CityId ?? value.FactionId);
        var label = text.TemplateKey.Split('.').Last().Replace('_', ' ');
        var details = string.Join(", ", args.Where(value => !string.IsNullOrWhiteSpace(value)));
        return details.Length == 0 ? label : $"{label} · {details}";
    }
}
