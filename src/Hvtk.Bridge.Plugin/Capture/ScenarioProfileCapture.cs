using Hvtk.Bridge.Game.Interop.Runtime;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Capture;

/// <summary>
/// Captures optional runtime scenario identity proof and loaded gentry-clan anchor family records
/// for deceased/off-roster members not already carrying a complete live family snapshot in the tick.
/// </summary>
internal static class ScenarioProfileCapture
{
    public const string VanillaProfileId = "vanilla-27142855";
    public const string ExpectedHeroSha256 = "8037c8937945dcf0de1d7b3a133a2daeacf2b09a3c3ec44ab26df0810b8ce42d";
    public const string ExpectedStoryHeroSha256 = "8d2bc5bddb2df41b94ba49ef8b23106dd106926c7735883cb8bd5c97e60eb1c8";
    public const string ExpectedGentrySha256 = "7b5713131586871a548e9fa1fc3b8bcc18bf5f3ae193349b9f89b6b3c5426b55";

    public static NativeScenarioProfileSnapshot? Capture(
        GameMetadata? metadata,
        Func<string, NativeFamilySnapshot?> readRuntimeFamily,
        IReadOnlySet<string>? alreadyCapturedLiveFamilyIds = null,
        Action<string>? warn = null)
    {
        if (metadata == null)
            return null;

        var hashesMatch =
            string.Equals(metadata.HeroCatalogueSha256, ExpectedHeroSha256, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(metadata.StoryHeroCatalogueSha256, ExpectedStoryHeroSha256, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(metadata.GentryCatalogueSha256, ExpectedGentrySha256, StringComparison.OrdinalIgnoreCase);

        if (!metadata.ScenarioClansComplete || metadata.ScenarioClans.Count == 0)
        {
            return new NativeScenarioProfileSnapshot(
                ProfileId: hashesMatch ? VanillaProfileId : null,
                HeroCatalogueSha256: metadata.HeroCatalogueSha256,
                StoryHeroCatalogueSha256: metadata.StoryHeroCatalogueSha256,
                GentryCatalogueSha256: metadata.GentryCatalogueSha256,
                AnchorFamilies: null);
        }

        var targetIds = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var clan in metadata.ScenarioClans.Values)
        {
            if (clan.MemberHeroIds == null)
                continue;
            foreach (var memberId in clan.MemberHeroIds)
            {
                if (!string.IsNullOrWhiteSpace(memberId) &&
                    (alreadyCapturedLiveFamilyIds == null || !alreadyCapturedLiveFamilyIds.Contains(memberId)))
                {
                    targetIds.Add(memberId);
                }
            }
        }

        var anchors = new SortedDictionary<string, NativeFamilySnapshot>(StringComparer.Ordinal);
        foreach (var id in targetIds)
        {
            try
            {
                var snap = readRuntimeFamily(id);
                if (snap != null)
                    anchors[id] = snap;
            }
            catch (Exception ex)
            {
                warn?.Invoke($"Scenario profile anchor read failed for '{id}': {ex.GetType().Name}: {ex.Message}");
            }
        }

        return new NativeScenarioProfileSnapshot(
            ProfileId: hashesMatch ? VanillaProfileId : null,
            HeroCatalogueSha256: metadata.HeroCatalogueSha256,
            StoryHeroCatalogueSha256: metadata.StoryHeroCatalogueSha256,
            GentryCatalogueSha256: metadata.GentryCatalogueSha256,
            AnchorFamilies: anchors.Count > 0 ? anchors : null);
    }
}
