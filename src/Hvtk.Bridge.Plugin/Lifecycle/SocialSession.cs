using Hvtk.Bridge.Game.Commands;
using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;
using Hvtk.Bridge.Sync;

namespace Hvtk.Bridge.Game.Lifecycle;

// Accessed by the optional Social UI on the game thread.
public sealed class SocialSession
{
    private readonly BridgeConnection connection;
    private readonly WorldSession world;
    private bool active = true;

    internal SocialSession(BridgeConnection connection, WorldSession world, string playerId)
    {
        this.connection = connection;
        this.world = world;
        PlayerId = playerId;
    }

    public string PlayerId { get; }
    public IReadOnlyList<(HeroRef Hero, bool InPlayerCircle)> Roster { get; internal set; } = Array.Empty<(HeroRef, bool)>();
    public IReadOnlyDictionary<string, string> ReferencedHeroNames { get; internal set; } = new Dictionary<string, string>(StringComparer.Ordinal);
    public IReadOnlySet<string> DeceasedHeroIds { get; internal set; } = new HashSet<string>(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, HeroGender> HeroGenders { get; internal set; } = new Dictionary<string, HeroGender>(StringComparer.Ordinal);
    public BridgeConnectionState ConnectionState => connection.State;
    internal void Invalidate() => active = false;
    public bool CanPresent => active && WorldInterop.CanShowSocialUi();

    public Task<SocialJournal> ReadJournal(
        string? heroId,
        string[]? participantIds,
        CancellationToken cancellationToken,
        int? limit = null,
        string? category = null) =>
        connection.ReadJournal(world, heroId, cancellationToken, participantIds, limit, category);

    public Task<PlayerCrushes> ReadCrushes(CancellationToken cancellationToken) =>
        connection.ReadCrushes(world, cancellationToken);

    public Task<PlayerCrushStatus> SetCrush(string heroId, bool isCrush, CancellationToken cancellationToken) =>
        connection.SetCrush(world, heroId, isCrush, cancellationToken);

    public RelationMetrics? ReadMetrics(string heroId) =>
        CanPresent ? WorldInterop.ReadMetrics(heroId, PlayerId) : null;

    public static string CurrentGameLanguage => WorldInterop.CurrentLanguage;

    public string? FindCityName(string cityId) => active ? WorldInterop.FindCityName(cityId) : null;

    public PromptPlayerChoice? PendingChoice() => world.PendingCommands().OfType<PromptPlayerChoice>()
        .FirstOrDefault(prompt => prompt.Choices.Count > 0);

    public bool HasPendingChoice(string commandId) =>
        active && world.PendingCommands().OfType<PromptPlayerChoice>()
            .Any(command => command.CommandId == commandId);

    public bool SubmitChoice(PromptPlayerChoice prompt, int index) =>
        index >= 0 && index < prompt.Choices.Count && HasPendingChoice(prompt.CommandId) &&
        WorldInterop.Date() is { } date && world.Enqueue(new PlayerDecision(prompt.CommandId, index, date));

    public static string Render(LocalizedText text) => NotificationRenderer.Render(text);
}
