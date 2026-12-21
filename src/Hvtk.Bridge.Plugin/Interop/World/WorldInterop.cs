using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Game.Interop.Bonds;
using Hvtk.Bridge.Game.Interop.Runtime;

using HeroRecord = COAEICEFHJA;
using NativeWorldState = FDJBDOAONLG;
using GameDataTables = OOAOLFDEOIM;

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

    public static PlayerHandle? Player => NativeWorldState.MLPIBOOODNN is { } hero ? new PlayerHandle(hero) : null;
    public static bool HasRoster => GameDataTables.DBFAOPOHEEP != null;

    public static GameDate? Date()
    {
        var year = NativeWorldState.BPKIPEOHPLF();
        var month = NativeWorldState.JMBMOLPLHEE();
        var day = NativeWorldState.HEFHGCJOGCE();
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

    private static string? ScenarioId() => EmptyAsNull(NativeWorldState.MAFILNACDDD?.ICNMNMIAOIJ?.GNBJMIDPNMF);

    public static HeroRecord? FindHero(string id) =>
        GameDataTables.DBFAOPOHEEP is { } heroes && heroes.TryGetValue(id, out var hero) ? hero : null;

    public static string? FindCityName(string id) =>
        AKPDLMELHJO.GLCKKGJNMFO is { } cities && cities.TryGetValue(id, out var city)
            ? EmptyAsNull(city?.JMJGHPPALCM(false))
            : null;

    public static List<string> RosterIds()
    {
        var ids = new List<string>();
        if (GameDataTables.DBFAOPOHEEP is not { } heroes)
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
            toastBindingReady = typeof(JGPEBEJLCDM).GetMethods()
                .Any(m => m.Name == nameof(JGPEBEJLCDM.JHHJANLFFIO));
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
        NativeWorldState.MLPIBOOODNN != null && !ConversationCtrl.IsOpened() && !De_Controller.m_isInDebate && Wa_Controller.m_warInfo == null;

    private static string? EmptyAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static RelationMetrics? ReadMetrics(string heroId, string playerId) =>
        FindHero(heroId) is { AMPFPDCFKML: not null } hero ? HeroInterop.Read(hero, playerId) : null;

    public static bool ApplyMetrics(string partner, string player, RelationMetrics delta)
    {
        var npc = FindHero(partner);
        if (npc?.State() == null)
            return false;
        HeroInterop.Apply(npc, player, delta);
        return true;
    }

    public bool ApplyBond(
        string commandId,
        string firstId,
        string secondId,
        HeroRelationType type,
        Action<string>? log = null)
    {
        var normalized = PlayerBondEventCatalog.Normalize(type);
        var playerId = Player?.Id;
        if (!string.IsNullOrWhiteSpace(playerId)
            && (string.Equals(firstId, playerId, StringComparison.Ordinal)
                || string.Equals(secondId, playerId, StringComparison.Ordinal)))
        {
            var npcId = string.Equals(firstId, playerId, StringComparison.Ordinal) ? secondId : firstId;
            var npc = FindHero(npcId);
            if (npc?.State() == null)
                return false;
            var npcHasSpouse = bonds.HasAnySpouse(npc);
            if (normalized == HeroRelationType.SWORN_SIBLING)
            {
                if (HeroInterop.IsNativePlayerSpouse(npcId) || HeroInterop.IsNativePlayerLover(npcId))
                {
                    log?.Invoke($"Blocked SWORN_SIBLING for {npcId}: native player spouse or lover.");
                    bonds.ClearSworn(Player!.Native, npc, log);
                    return true;
                }
                var player = Player!.Native;
                return PlayerSwornBondInterop.Apply(commandId, npcId,
                    () => PlayerBondEventInterop.TryTrigger(npcId, normalized, npcHasSpouse, log),
                    () => player.State()?.CBNFNNLDMML?.ContainsKey(npcId) == true &&
                        npc.State().CBNFNNLDMML?.ContainsKey(playerId) == true,
                    () =>
                    {
                        if (!bonds.Apply(player, npc, normalized, log) ||
                            !bonds.NormalizeSworn(player, npc, log))
                            return false;
                        // The Brother category marks the player's sworn
                        // circle; NPC-to-NPC bonds must not set it (the
                        // native panel then lists the partner twice).
                        BondInterop.SetBrotherCategory(npc);
                        return true;
                    });
            }
            if (normalized is HeroRelationType.LOVER or HeroRelationType.SPOUSE)
            {
                var playerHero = Player!.Native;
                return PlayerRomanceBondInterop.Apply(commandId, npcId, normalized, npcHasSpouse,
                    Date()?.GameDay ?? -1,
                    () => normalized == HeroRelationType.SPOUSE
                        ? bonds.AreSpouses(playerHero, npc) || HeroInterop.IsNativePlayerSpouse(npcId)
                        : bonds.AreLovers(playerHero, npc) || bonds.AreSpouses(playerHero, npc) ||
                            HeroInterop.IsNativePlayerLover(npcId) || HeroInterop.IsNativePlayerSpouse(npcId),
                    log);
            }
            return PlayerBondEventInterop.TryTrigger(npcId, normalized, npcHasSpouse, log);
        }

        if (normalized is not (HeroRelationType.SWORN_SIBLING or HeroRelationType.SPOUSE or HeroRelationType.LOVER))
            return true;

        var first = FindHero(firstId);
        var second = FindHero(secondId);
        if (first?.State() == null || second?.State() == null)
            return false;
        if (normalized == HeroRelationType.SWORN_SIBLING &&
            (bonds.AreSpouses(first, second) || bonds.AreLovers(first, second)))
        {
            log?.Invoke($"Blocked SWORN_SIBLING for {firstId}<->{secondId}: native spouses or lovers.");
            bonds.ClearSworn(first, second, log);
            return true;
        }
        var applied = bonds.Apply(first, second, normalized, log);
        if (applied && normalized == HeroRelationType.SWORN_SIBLING)
            applied = bonds.NormalizeSworn(first, second, log, promoteLevel: false);
        if (applied && normalized is HeroRelationType.SPOUSE or HeroRelationType.LOVER)
            bonds.ClearSworn(first, second, log);
        if (!applied)
            throw new InvalidOperationException($"Persistent {normalized} bindings could not be verified.");
        return true;
    }

    public static void ResetPendingBonds()
    {
        PlayerSwornBondInterop.Reset();
        PlayerRomanceBondInterop.Reset();
    }

    public static void ShowToast(string message) =>
        JGPEBEJLCDM.JHHJANLFFIO(message, 4.5f, false, false, false);

    // UI_SettingUI.DropdownLanguageChange writes the selected native enum here.
    public static string CurrentLanguage => KOGPOGOOCEH.PEKODDNGKOH switch
    {
        JGGHOCOHFOI.Chinese => "zh-Hans",
        JGGHOCOHFOI.ChineseTc => "zh-Hant",
        JGGHOCOHFOI.Japanese => "ja",
        JGGHOCOHFOI.Korean => "ko",
        _ => "en",
    };
}
