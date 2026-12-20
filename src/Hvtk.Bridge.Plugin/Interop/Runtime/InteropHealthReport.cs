using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.Runtime;

internal sealed record HookHealthSummary(
    bool SupportedHash,
    bool FrameHookReady,
    bool LoadHookReady,
    int BattleHooksInstalled,
    int BattleHooksTotal,
    IReadOnlyList<string> MissingHooks)
{
    public static HookHealthSummary Empty { get; } = new(false, false, false, 0, 4, Array.Empty<string>());

    public int InstalledCount => (FrameHookReady ? 1 : 0) + (LoadHookReady ? 1 : 0) + BattleHooksInstalled;
    public int TotalCount => 2 + BattleHooksTotal;
    public bool AllHooksReady => FrameHookReady && LoadHookReady && BattleHooksInstalled == BattleHooksTotal;

    public string FormatStartupSummary()
    {
        var hash = SupportedHash ? "supported" : "unverified";
        var baseText = $"hash={hash}, hooks={InstalledCount}/{TotalCount} " +
            $"(frame={(FrameHookReady ? "ok" : "missing")}, load={(LoadHookReady ? "ok" : "missing")}, " +
            $"battle={BattleHooksInstalled}/{BattleHooksTotal})";
        return MissingHooks.Count == 0
            ? baseText
            : $"{baseText}, missing=[{string.Join(", ", MissingHooks)}]";
    }

    public string FormatCompact()
    {
        var text = $"{InstalledCount}/{TotalCount}(f={(FrameHookReady ? "ok" : "miss")},l={(LoadHookReady ? "ok" : "miss")},b={BattleHooksInstalled}/{BattleHooksTotal})";
        return MissingHooks.Count == 0 ? text : $"{text} missing=[{string.Join(", ", MissingHooks)}]";
    }
}

internal sealed record BondBindingHealth(
    HeroRelationType RelationType,
    DiscoveryMode Mode,
    string? StateProperty,
    string? StateType,
    string? HeroProperty,
    int SampleCount,
    int StateScore,
    int HeroScore)
{
    public bool IsVerified => StateProperty != null && Mode != DiscoveryMode.Unverified;

    public string FormatCompact() =>
        $"{RuntimeFieldMatcher.FormatMode(Mode)}({StateProperty ?? "<none>"}/{HeroProperty ?? "<none>"})";
}

internal sealed record InteropHealthReport(
    HookHealthSummary Hooks,
    string PlayerId,
    bool HasPlayerState,
    string? ScenarioId,
    string DateText,
    int RosterCount,
    int EligibleCount,
    int MetadataHeroCount,
    int MetadataProvinceCount,
    bool WorldProbeOk,
    string? WorldProbeError,
    bool HeroProbeOk,
    string? HeroProbeError,
    bool UiProbeOk,
    bool CanShowSocialUi,
    string Language,
    bool ToastBindingReady,
    string? UiProbeError,
    BondBindingHealth? Sworn,
    BondBindingHealth? Spouse,
    BondBindingHealth? RelationLevels = null)
{
    public bool HasCriticalFailure =>
        !Hooks.AllHooksReady || !WorldProbeOk || !HeroProbeOk || !UiProbeOk || !ToastBindingReady ||
        !HasPlayerState || string.IsNullOrWhiteSpace(ScenarioId) || RosterCount == 0 || EligibleCount == 0;

    public bool IsPartial =>
        !HasCriticalFailure &&
        (MetadataHeroCount == 0 || Sworn?.IsVerified != true || Spouse?.IsVerified != true || RelationLevels is { IsVerified: false });

    public string Status => HasCriticalFailure ? "DEGRADED" : IsPartial ? "PARTIAL" : "OK";
    public bool ShouldWarn => HasCriticalFailure || IsPartial;

    public string FormatEnterWorldSummary()
    {
        var worldStatus = WorldProbeOk && HasPlayerState && !string.IsNullOrWhiteSpace(ScenarioId) && RosterCount > 0 && EligibleCount > 0
            ? "ok"
            : $"err({WorldProbeError ?? "incomplete"})";
        var heroStatus = HeroProbeOk ? "ok" : $"err({HeroProbeError ?? "failed"})";
        var uiStatus = UiProbeOk && ToastBindingReady
            ? $"ok(canShow={CanShowSocialUi},lang={Language},toast=ok)"
            : $"err({UiProbeError ?? (ToastBindingReady ? "probe" : "toast-missing")})";
        var swornText = Sworn?.FormatCompact() ?? "unverified(<none>/<none>)";
        var spouseText = Spouse?.FormatCompact() ?? "unverified(<none>/<none>)";
        var levelsText = RelationLevels != null ? $", levels:{RelationLevels.FormatCompact()}" : "";

        return $"Social Bridge Interop Health [EnterWorld]: status={Status} | " +
            $"world={worldStatus} (player={PlayerId}, state={HasPlayerState}, scenario={ScenarioId ?? "<none>"}, date={DateText}, roster={RosterCount}, eligible={EligibleCount}, meta={MetadataHeroCount}h/{MetadataProvinceCount}p) | " +
            $"hero={heroStatus} | " +
            $"bonds=sworn:{swornText}, spouse:{spouseText}{levelsText} | " +
            $"hooks={Hooks.FormatCompact()} | " +
            $"ui={uiStatus}";
    }
}
