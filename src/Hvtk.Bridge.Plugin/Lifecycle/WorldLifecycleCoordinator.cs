using BepInEx.Logging;
using Hvtk.Bridge.Game.Capture;
using Hvtk.Bridge.Game.Commands;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Sync;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Lifecycle;

internal sealed class WorldLifecycleCoordinator
{
    private readonly ManualLogSource log;
    private readonly BattleEventCapturer battles = new();
    private readonly BridgeConnection connection;
    private readonly Task<GameMetadata> loadingMetadata;
    private WorldInterop? game;
    private WorldSession? session;
    private GameDate? observedDate;
    private GameDate? sentDate;
    private IntPtr playerPointer;
    private string? playerId;
    private SocialSession? socialSession;
    private SnapshotCapturer? capture;
    private long nextFrame;
    private bool frameSeen;
    private string? startupWait;
    private string? previousFrameError;

    public WorldLifecycleCoordinator(BridgeConnection connection,
        Task<GameMetadata> loadingMetadata, ManualLogSource log)
    {
        this.connection = connection;
        this.loadingMetadata = loadingMetadata;
        this.log = log;
    }

    public SocialSession? ActiveSocialSession => socialSession;

#if HVTK_DEVTOOLS
    /// <summary>Hand-off queue drained on the game thread in Frame; fed by the devtools HTTP listener.</summary>
    public DevToolsQueue DevToolsQueue { get; } = new();

    public DevToolsHealth DevToolsHealth()
    {
        var currentSession = session;
        var currentPlayerId = playerId;
        return new(BridgeOnline: true, WorldReady: currentSession != null && currentPlayerId != null, PlayerId: currentPlayerId);
    }

    public DevToolsRoster? DevToolsRoster()
    {
        var currentSession = session;
        var currentPlayerId = playerId;
        var currentSocial = socialSession;
        if (currentSession == null || currentPlayerId == null || currentSocial == null)
            return null;
        var heroes = currentSocial.Roster
            .Select(entry => new DevToolsHeroRef(entry.Hero.HeroId, entry.Hero.Name))
            .ToList();
        return new DevToolsRoster(currentPlayerId, heroes);
    }

    private void DrainDevToolsQueue()
    {
        while (DevToolsQueue.TryDequeue(out var pending))
        {
            if (pending.IsCancelled)
                continue;
            try
            {
                if (pending.Request.HeroId == playerId)
                {
                    pending.Completion.TrySetException(new InvalidOperationException("invalid-target"));
                    continue;
                }
                var result = game!.ApplyDevToolsMetrics(pending.Request.HeroId, playerId!, pending.Request);
                if (result == null)
                    pending.Completion.TrySetException(new InvalidOperationException("hero-not-found"));
                else
                    pending.Completion.TrySetResult(result);
            }
            catch (Exception ex)
            {
                pending.Completion.TrySetException(ex);
            }
        }
    }
#endif

    public void SaveLoaded(bool success)
    {
        if (!success)
            return;
        log.LogInfo("Social Bridge save loaded; waiting for EventSystem.Update.");
        frameSeen = false;
        startupWait = null;
        LeaveWorld();
    }

    public void Frame()
    {
        if (!frameSeen)
        {
            frameSeen = true;
            log.LogInfo("Social Bridge Frame reached from EventSystem.Update.");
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
                if (!loadingMetadata.IsCompletedSuccessfully)
                {
                    var status = loadingMetadata.Exception?.GetBaseException().Message
                        ?? loadingMetadata.Status.ToString();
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
                var campaign = game.Campaign(player, "", "", out var missingIdentity);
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
                stage = "checking saved native sworn bonds";
                SwornBondSaveInterop.RestoreLoadedPairs(player.Native);
                stage = "discovering native bonds";
                game.BindBonds(ids, log.LogInfo);
                stage = "checking interop health";
                var health = game.CheckHealth(player, date, ids, campaign.ScenarioId);
                if (health.ShouldWarn)
                    log.LogWarning(health.FormatEnterWorldSummary());
                else
                    log.LogInfo(health.FormatEnterWorldSummary());
                stage = "entering the world";
                session = connection.EnterWorld(campaign, date, new HeroRef(playerId, campaign.PlayerName, player.Faction));
                socialSession = new SocialSession(connection, session, playerId);
                startupWait = null;
                log.LogInfo($"Social Bridge EnterWorld completed for {date.Year}-{date.Month:D2}-{date.Day:D2}; campaign sync queued.");
                capture = new SnapshotCapturer(date, ids, message => log.LogWarning(message));
            }

            stage = "processing the active world";
            if (observedDate != date)
                battles.Prune(date);
            observedDate = date;
            session!.ObserveDate(date);
            CollectSnapshot(date, player);
            if (WorldInterop.CanShowSocialUi())
            {
                var pending = session.PendingCommands();
                string? liveRepairSnapshotId = null;
                NativeHeroIdentitySnapshot? liveIdentities = null;
                HashSet<string>? liveActiveIds = null;
                HashSet<string>? liveDeceasedIds = null;
                if (pending.Any(static c => c is RevokeRelation))
                {
                    try { liveIdentities = NativeWorldBindings.CaptureHeroIdentities(log.LogWarning); }
                    catch (Exception ex) { log.LogWarning($"Live hero identities unavailable before repair: {ex.GetType().Name}: {ex.Message}"); }
                    liveActiveIds = HeroIdentityNormalizer.SelectActiveHeroIds(
                        WorldInterop.RosterIds,
                        id => HeroInterop.IsActiveHero(id, playerId!),
                        log.LogWarning);
                    try
                    {
                        var classified = game.Heroes.ClassifyDeaths(date.Year, liveActiveIds, log.LogWarning);
                        if (classified != null)
                            liveDeceasedIds = new HashSet<string>(classified.DeceasedHeroIds, StringComparer.Ordinal);
                    }
                    catch (Exception ex) { log.LogWarning($"Live deceased list unavailable before repair: {ex.GetType().Name}: {ex.Message}"); }
                    liveRepairSnapshotId = liveActiveIds != null
                        ? session.ComputeRepairSnapshotId(liveIdentities, liveActiveIds)
                        : null;
                }
                CommandExecutor.ApplyPending(game, player, date, pending,
                    session.AppliedCommand, session.UnavailableCommand, log.LogWarning,
                    session.AppliedRepairCommand, liveRepairSnapshotId ?? session.RepairSnapshotId,
                    liveIdentities, liveActiveIds, liveDeceasedIds);
            }
#if HVTK_DEVTOOLS
            DrainDevToolsQueue();
#endif
            previousFrameError = null;
        }
        catch (Exception ex)
        {
            var error = $"{stage}: {ex.Message}";
            if (previousFrameError != error)
                log.LogWarning($"Social Bridge game update failed while {error}");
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
            log.LogInfo($"Social Bridge Frame waiting for {reason}.");
        startupWait = reason;
    }

    private void CollectSnapshot(GameDate date, PlayerHandle player)
    {
        if (sentDate == date)
            return;
        if (capture?.Date != date)
            capture = new SnapshotCapturer(date, WorldInterop.RosterIds(), message => log.LogWarning(message));

        if (!capture.Advance(game!.Heroes, playerId!, player))
            return;
        // Abort stale capture if the world date changed or rewound while advancing across frames.
        if (WorldInterop.Date() != date)
        {
            capture = null;
            return;
        }
        var captureActiveIds = new HashSet<string>(capture.Heroes.Select(static h => h.HeroId), StringComparer.Ordinal);
        IReadOnlyList<string>? deceasedHeroIds = null;
        IReadOnlyList<string>? preBirthDeathHeroIds = null;
        try
        {
            var classified = game!.Heroes.ClassifyDeaths(date.Year, captureActiveIds, log.LogWarning);
            if (classified != null)
            {
                deceasedHeroIds = classified.DeceasedHeroIds;
                preBirthDeathHeroIds = classified.PreBirthDeathHeroIds;
            }
        }
        catch (Exception ex)
        {
            log.LogWarning(
                $"Deceased hero IDs unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        IReadOnlyDictionary<string, NativeClanSnapshot>? scenarioClans = null;
        if (loadingMetadata.IsCompletedSuccessfully && loadingMetadata.Result.ScenarioClansComplete)
            scenarioClans = loadingMetadata.Result.ScenarioClans;
        IReadOnlyDictionary<string, NativeClanSnapshot>? liveClans = null;
        try { liveClans = NativeOrganizationBindings.CaptureLiveClans(); }
        catch (Exception ex)
        {
            log.LogWarning($"Live clan rosters unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        NativeHouseholdSnapshot? playerHousehold = null;
        try { playerHousehold = NativeOrganizationBindings.CapturePlayerHousehold(playerId!); }
        catch (Exception ex)
        {
            log.LogWarning($"Player household roster unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        // Display-name resolution is optional directory data; its failure
        // must never lose the DayTick observations themselves.
        IReadOnlyDictionary<string, string>? referencedNames = null;
        try { referencedNames = game!.Heroes.ReferencedNames(capture.Heroes, scenarioClans, liveClans, playerHousehold); }
        catch (Exception ex)
        {
            log.LogWarning(
                $"Referenced hero names unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        NativeScenarioProfileSnapshot? scenarioProfile = null;
        try
        {
            var alreadyCapturedLiveFamilyIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var hero in capture.Heroes)
            {
                var live = hero.NativeSocial?.LiveFamily;
                if (live is { Fathers: not null, Mothers: not null, Children: not null, Siblings: not null })
                    alreadyCapturedLiveFamilyIds.Add(hero.HeroId);
            }
            scenarioProfile = ScenarioProfileCapture.Capture(
                loadingMetadata.IsCompletedSuccessfully ? loadingMetadata.Result : null,
                id =>
                {
                    var hero = WorldInterop.FindHero(id);
                    return hero == null
                        ? null
                        : FamilyReader.Read(id, hero.FatherId, hero.MotherId, hero.ChildIds, hero.SiblingIds);
                },
                alreadyCapturedLiveFamilyIds,
                log.LogWarning);
        }
        catch (Exception ex)
        {
            log.LogWarning($"Scenario profile proof unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        NativeHeroIdentitySnapshot? heroIdentities = null;
        try
        {
            heroIdentities = NativeWorldBindings.CaptureHeroIdentities(log.LogWarning);
        }
        catch (Exception ex)
        {
            log.LogWarning($"Native hero identities unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        var repairSnapshotId = session!.ComputeRepairSnapshotId(heroIdentities, captureActiveIds);
        if (capture.Heroes.Count > 0 && session!.Enqueue(new DayTick(
            date, capture.Heroes, referencedNames, deceasedHeroIds, scenarioClans, liveClans, playerHousehold, scenarioProfile, repairSnapshotId, heroIdentities, preBirthDeathHeroIds)))
        {
            sentDate = date;
            socialSession!.Roster = capture.SocialRoster.AsReadOnly();
            socialSession!.ReferencedHeroNames = referencedNames ?? new Dictionary<string, string>(StringComparer.Ordinal);
            socialSession!.DeceasedHeroIds = deceasedHeroIds != null
                ? new HashSet<string>(deceasedHeroIds, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            var metadataHeroes = loadingMetadata.IsCompletedSuccessfully ? loadingMetadata.Result.Heroes : null;
            IEnumerable<string> offRosterIds = (deceasedHeroIds ?? Array.Empty<string>())
                .Concat(referencedNames?.Keys ?? Enumerable.Empty<string>());
            socialSession!.HeroGenders = HeroGenderResolver.ResolveUiGenders(
                capture.HeroGenders,
                id => metadataHeroes != null && metadataHeroes.TryGetValue(id, out var baseline) ? baseline.Gender : null,
                heroIdentities,
                captureActiveIds,
                offRosterIds);
        }
        capture = null;
        if (sentDate != date)
            nextFrame = Environment.TickCount64 + 1_000;
    }

    public void LeaveWorld()
    {
#if HVTK_DEVTOOLS
        DevToolsQueue.FailAll("world-not-ready");
#endif
        WorldInterop.ResetPendingBonds();
        CommandExecutor.Reset();
        socialSession?.Invalidate();
        socialSession = null;
        connection.LeaveWorld();
        session = null;
        observedDate = null;
        sentDate = null;
        game?.ResetRepairProgress();
        capture = null;
        battles.Clear();
    }

    public void ReportBattle(BattleInterop? battle, int winner)
    {
        try
        {
            if (session == null)
                return;
            foreach (var item in battles.Capture(battle, winner, playerPointer, observedDate))
                if (!session.Enqueue(item))
                    log.LogWarning("Social Bridge outbox full. A battle event was dropped.");
        }
        catch (Exception ex)
        {
            log.LogWarning($"Social Bridge battle capture failed: {ex.Message}");
        }
    }
}
