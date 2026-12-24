namespace Hvtk.Bridge.Wire;

/// <summary>
/// Tooling-only wire shapes for the local devtools IPC between the
/// game-companion desktop app and the bridge plugin. These shapes are
/// deliberately outside the gameplay contract (hero-ai-contract): they
/// exist so a developer build can probe native metric setters directly
/// and read back the before/after counters.
/// </summary>
public sealed record DevToolsHealth(bool BridgeOnline, bool WorldReady, string? PlayerId = null);

public sealed record DevToolsHeroRef(string HeroId, string Name);

public sealed record DevToolsRoster(string PlayerId, IReadOnlyList<DevToolsHeroRef> Heroes);

public sealed record MetricAdjustRequest(string HeroId, RelationMetrics Delta, bool Adjust = false);

public sealed record MetricAdjustResult(
    string HeroId,
    bool Adjust,
    RelationMetrics RequestedDelta,
    RelationMetrics Before,
    RelationMetrics After);

public sealed record DevToolsError(string Error);
