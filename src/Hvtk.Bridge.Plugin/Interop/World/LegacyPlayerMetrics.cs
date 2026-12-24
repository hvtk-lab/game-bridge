using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Interop.World;

internal static class LegacyPlayerMetrics
{
    internal static RelationMetrics Resolve<T>(
        string id, string playerId, NativeSocialSnapshot? nativeSocial, T hero, Func<T, string, RelationMetrics> read)
    {
        if (id == playerId)
            return new RelationMetrics();
        if (nativeSocial?.PlayerRelationship is { } observed)
            return new RelationMetrics(
                observed.Metrics.Favor, observed.Metrics.Respect, observed.Metrics.Gratitude, observed.Metrics.Approval);
        // Legacy consumers persist zero counters. Let SnapshotCapturer skip
        // this hero if the required legacy read also fails.
        return read(hero, playerId);
    }
}
