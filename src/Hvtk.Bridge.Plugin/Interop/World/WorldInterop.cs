using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using HeroRecord = COAEICEFHJA;
using NativeLanguage = JGGHOCOHFOI;
using static Hvtk.Bridge.Game.Interop.World.NativeWorldBindings;

namespace Hvtk.Bridge.Game.Interop.World;

internal sealed class WorldInterop
{
    private readonly GameMetadata metadata;
    public HeroInterop Heroes { get; }
    private readonly BondInterop bonds;

    public WorldInterop(GameMetadata metadata)
    {
        this.metadata = metadata;
        bonds = new BondInterop(metadata);
        Heroes = new HeroInterop(metadata, bonds);
    }

    public static PlayerHandle? Player => PlayerHero is { } hero ? new PlayerHandle(hero) : null;
    public static bool HasRoster => HeroRoster != null;

    public static GameDate? Date()
    {
        var year = Year();
        var month = Month();
        var day = Day();
        return year > 0 && month is >= 1 and <= 12 && day is >= 1 and <= 31 ? new GameDate(year, month, day) : null;
    }

    public CampaignRef? Campaign(PlayerHandle player, string scenarioOverride, string branch, out string missingIdentity)
    {
        var id = player.Id;
        if (string.IsNullOrWhiteSpace(id))
        {
            missingIdentity = "player ID";
            return null;
        }
        var scenario = EmptyAsNull(scenarioOverride) ?? ScenarioId();
        if (scenario == null)
        {
            missingIdentity = "scenario ID";
            return null;
        }
        var birthYear = Heroes.BirthYear(player.Native);
        if (birthYear == null)
        {
            missingIdentity = "player birth year";
            return null;
        }
        missingIdentity = "";
        return new CampaignRef(id, scenario, Heroes.Name(player.Native), birthYear.Value, EmptyAsNull(branch));
    }

    private static string? ScenarioId() => EmptyAsNull(ScenarioKey);

    public static HeroRecord? FindHero(string id) =>
        HeroRoster is { } heroes && heroes.TryGetValue(id, out var hero) ? hero : null;

    public static string? FindCityName(string id) =>
        Cities is { } cities && cities.TryGetValue(id, out var city)
            ? EmptyAsNull(city?.CityName())
            : null;

    public static List<string> RosterIds()
    {
        var ids = new List<string>();
        if (HeroRoster is not { } heroes)
            return ids;
        foreach (var entry in heroes)
            if (!string.IsNullOrWhiteSpace(entry.Key))
                ids.Add(entry.Key);
        return ids;
    }

    public void BindBonds(IReadOnlyList<string> ids, Action<string>? log = null) => bonds.Discover(ids, log);

    public InteropHealthReport CheckHealth(PlayerHandle player, GameDate date, IReadOnlyList<string> ids, string? scenarioId)
    {
        var eligibleCount = 0;
        var worldProbeOk = true;
        string? worldProbeError = null;
        try
        {
            if (!HasRoster)
                throw new InvalidOperationException("roster-null");
            for (var i = 0; i < ids.Count; i++)
            {
                if (HeroInterop.Eligible(FindHero(ids[i])))
                    eligibleCount++;
            }
        }
        catch (Exception ex)
        {
            worldProbeOk = false;
            worldProbeError = ex.Message;
        }

        var heroProbeOk = true;
        string? heroProbeError = null;
        try
        {
            _ = HeroInterop.Read(player.Native, player.Id);
            _ = Heroes.Name(player.Native);
            _ = Heroes.BirthYear(player.Native);
        }
        catch (Exception ex)
        {
            heroProbeOk = false;
            heroProbeError = ex.Message;
        }

        var uiProbeOk = true;
        var canShowSocialUi = false;
        var language = "unknown";
        var toastBindingReady = false;
        string? uiProbeError = null;
        try
        {
            canShowSocialUi = CanShowSocialUi();
            language = CurrentLanguage;
            toastBindingReady = HasToastMethod();
        }
        catch (Exception ex)
        {
            uiProbeOk = false;
            uiProbeError = ex.Message;
        }

        return new InteropHealthReport(
            GameVersionInterop.LastHookHealth,
            player.Id,
            player.HasState,
            scenarioId ?? ScenarioId(),
            $"{date.Year}-{date.Month:D2}-{date.Day:D2}",
            ids.Count,
            eligibleCount,
            metadata.Heroes.Count,
            metadata.Provinces.Count,
            worldProbeOk,
            worldProbeError,
            heroProbeOk,
            heroProbeError,
            uiProbeOk,
            canShowSocialUi,
            language,
            toastBindingReady,
            uiProbeError,
            bonds.SwornHealth,
            bonds.SpouseHealth,
            bonds.RelationLevelHealth);
    }

    public static bool CanShowSocialUi() =>
        PlayerHero != null && !ConversationCtrl.IsOpened() && !De_Controller.m_isInDebate && Wa_Controller.m_warInfo == null;

    private static string? EmptyAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static RelationMetrics? ReadMetrics(string heroId, string playerId) =>
        FindHero(heroId) is { } hero && hero.State() is not null ? HeroInterop.Read(hero, playerId) : null;

    public bool ApplyMetrics(string partner, string player, AdjustRelationMetrics command)
    {
        var npc = FindHero(partner);
        if (npc?.State() == null)
            return false;
        bonds.TraceMetrics(npc, player, command, "before");
        HeroInterop.Apply(npc, player, command.Delta);
        bonds.TraceMetrics(npc, player, command, "after");
        return true;
    }

    /// <summary>
    /// Devtools-only probe (compiled in only for dev builds): applies a
    /// metric delta directly with an explicit native adjust flag (without
    /// production Favor compensation) and reads back counters, stage,
    /// displayed level/type, and profile limits. Returns null when the hero
    /// is unavailable.
    /// </summary>
    public MetricAdjustResult? ApplyDevToolsMetrics(string partner, string player, MetricAdjustRequest request)
    {
        var npc = FindHero(partner);
        if (npc?.State() == null)
            return null;
        var traceCommand = new AdjustRelationMetrics("devtools", new HeroPair(player, partner), request.Delta);
        bonds.TraceMetrics(npc, player, traceCommand, "before");
        var beforeState = HeroInterop.ReadProbeSnapshot(npc, player);
        HeroInterop.ApplyDirect(npc, request.Delta, request.Adjust);
        var afterState = HeroInterop.ReadProbeSnapshot(npc, player);
        var limits = HeroInterop.ReadProfileLimits(npc);
        bonds.TraceMetrics(npc, player, traceCommand, "after");
        return new MetricAdjustResult(
            partner,
            request.Adjust,
            request.Delta,
            beforeState.Metrics,
            afterState.Metrics,
            beforeState,
            afterState,
            limits);
    }

    public bool ApplyBond(
        string commandId,
        string firstId,
        string secondId,
        BondType relation,
        Action<string>? log = null)
    {
        var playerId = Player?.Id;
        if (!string.IsNullOrWhiteSpace(playerId)
            && (string.Equals(firstId, playerId, StringComparison.Ordinal)
                || string.Equals(secondId, playerId, StringComparison.Ordinal)))
        {
            var npcId = string.Equals(firstId, playerId, StringComparison.Ordinal) ? secondId : firstId;
            var npc = FindHero(npcId);
            if (npc?.State() == null)
                return false;
            var playerHero = Player!.Native;
            if (HeroInterop.IsNativePlayerBloodRelative(npcId, npc, playerHero, playerId) ||
                IsNativeOrMetadataFamily(playerHero, npc))
            {
                log?.Invoke($"Blocked {relation} for {playerId}<->{npcId}: native family / blood or same-clan relative.");
                return true;
            }
            var npcHasSpouse = bonds.HasAnySpouse(npc);
            if (relation == BondType.SWORN_BOND)
            {
                if (HeroInterop.IsNativePlayerSpouse(npcId) || HeroInterop.IsNativePlayerLover(npcId))
                {
                    log?.Invoke($"Blocked SWORN_BOND for {npcId}: native player spouse or romantic partner.");
                    bonds.ClearSworn(playerHero, npc, log);
                    return true;
                }
                bool HasBothBonds() => playerHero.State()?.SwornBonds()?.ContainsKey(npcId) == true &&
                    npc.State()?.SwornBonds()?.ContainsKey(playerId) == true;
                return PlayerSwornBondInterop.Apply(commandId, npcId,
                    () => PlayerBondEventInterop.TryTrigger(npcId, relation, npcHasSpouse, log),
                    HasBothBonds,
                    () =>
                    {
                        // Never mask a failed native sworn ceremony with a synthetic bond write.
                        // Native RelationUp (1903005) writes both bond directions, floors at 700,
                        // and sets the Brother stage; PlayerSwornBondInterop verifies HasBothBonds().
                        SwornBondSaveInterop.TrackPair(playerId, npcId);
                        return true;
                    });
            }
            return PlayerRomanceBondInterop.Apply(commandId, npcId, relation, npcHasSpouse,
                Date()?.GameDay ?? -1,
                () => relation == BondType.SPOUSE
                    ? bonds.AreSpouses(playerHero, npc) || HeroInterop.IsNativePlayerSpouse(npcId)
                    : bonds.AreLovers(playerHero, npc) || bonds.AreSpouses(playerHero, npc) ||
                        HeroInterop.IsNativePlayerLover(npcId) || HeroInterop.IsNativePlayerSpouse(npcId),
                log);
        }

        var first = FindHero(firstId);
        var second = FindHero(secondId);
        if (first?.State() == null || second?.State() == null)
            return false;
        if (IsNativeOrMetadataFamily(first, second))
        {
            log?.Invoke($"Blocked {relation} for {firstId}<->{secondId}: native family / blood or same-clan relative.");
            return true;
        }
        if (relation == BondType.SWORN_BOND &&
            (bonds.AreSpouses(first, second) || bonds.AreLovers(first, second)))
        {
            log?.Invoke($"Blocked SWORN_BOND for {firstId}<->{secondId}: native spouses or romantic partners.");
            bonds.ClearSworn(first, second, log);
            return true;
        }
        var applied = bonds.Apply(first, second, relation, log);
        if (applied && relation == BondType.SWORN_BOND)
            applied = bonds.NormalizeNpcSworn(first, second, log);
        if (applied && relation is BondType.SPOUSE or BondType.BELOVED or BondType.LOVER)
        {
            bonds.ClearSworn(first, second, log);
            bonds.ClearRelationLevels(first, second, log);
        }
        if (!applied)
            throw new InvalidOperationException($"Persistent {relation} bindings could not be verified.");
        return true;
    }

    public bool RevokeBond(
        string firstId,
        string secondId,
        BondType relation,
        Action<string>? log = null)
    {
        if (relation == BondType.SPOUSE)
        {
            log?.Invoke($"Ignored RevokeBond(SPOUSE) for {firstId}<->{secondId}: marriages are never auto-revoked.");
            return true;
        }
        var first = FindHero(firstId);
        var second = FindHero(secondId);
        if (first?.State() == null || second?.State() == null)
            return false;

        if (relation == BondType.SWORN_BOND)
        {
            bonds.ClearSworn(first, second, log);
            return true;
        }
        if (relation is BondType.BELOVED or BondType.LOVER)
        {
            bonds.ClearNonSpouseRomance(first, second, log);
            return true;
        }
        return true;
    }

    private bool IsNativeOrMetadataFamily(HeroRecord first, HeroRecord second)
    {
        var firstId = first.NativeId();
        var secondId = second.NativeId();
        try
        {
            if (first.IsFamily(secondId) || second.IsFamily(firstId))
                return true;
        }
        catch { /* unavailable */ }

        if (metadata.Heroes.TryGetValue(firstId, out var firstMeta) &&
            firstMeta.FamilyRoles?.ContainsKey(secondId) == true)
            return true;
        if (metadata.Heroes.TryGetValue(secondId, out var secondMeta) &&
            secondMeta.FamilyRoles?.ContainsKey(firstId) == true)
            return true;
        if (metadata.Heroes.TryGetValue(firstId, out var metaA) &&
            metadata.Heroes.TryGetValue(secondId, out var metaB) &&
            metaA.ClanIds is { Count: > 0 } clansA &&
            metaB.ClanIds is { Count: > 0 } clansB)
        {
            for (var i = 0; i < clansA.Count; i++)
                for (var j = 0; j < clansB.Count; j++)
                    if (string.Equals(clansA[i], clansB[j], StringComparison.Ordinal))
                        return true;
        }
        return false;
    }

    public static void ResetPendingBonds()
    {
        PlayerSwornBondInterop.Reset();
        PlayerRomanceBondInterop.Reset();
    }

    public static void ShowToast(string message) =>
        NativeWorldBindings.ShowToast(message);

    // UI_SettingUI.DropdownLanguageChange writes the selected native enum here.
    public static string CurrentLanguage => Language switch
    {
        NativeLanguage.Chinese => "zh-Hans",
        NativeLanguage.ChineseTc => "zh-Hant",
        NativeLanguage.Japanese => "ja",
        NativeLanguage.Korean => "ko",
        _ => "en",
    };
}
