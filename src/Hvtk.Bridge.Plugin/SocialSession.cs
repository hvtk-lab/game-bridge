namespace Hvtk.Bridge.Game;

// Accessed by the optional Social UI on the game thread.
public sealed class SocialSession
{
    private readonly BridgeConnection connection;
    private readonly WorldSession world;

    internal SocialSession(BridgeConnection connection, WorldSession world, string playerId)
    {
        this.connection = connection;
        this.world = world;
        PlayerId = playerId;
    }

    public string PlayerId { get; }
    public IReadOnlyList<(HeroRef Hero, bool InPlayerCircle)> Roster { get; internal set; } = Array.Empty<(HeroRef, bool)>();
    public BridgeConnectionState ConnectionState => connection.State;
    public bool CanPresent => Plugin.ActiveSocialSession == this && GameWorld.CanShowSocialUi();

    public Task<SocialJournal> ReadJournal(string? heroId, string[]? participantIds, CancellationToken cancellationToken) =>
        connection.ReadJournal(world, heroId, cancellationToken, participantIds);

    public Task<SocialSettings> UpdateSettings(SocialSettings settings, CancellationToken cancellationToken) =>
        connection.UpdateSocialSettings(settings, cancellationToken);

    public RelationMetrics? ReadMetrics(string heroId) =>
        CanPresent && GameWorld.FindHero(heroId) is { AMPFPDCFKML: not null } npc
            ? NativeMetrics.Read(npc, PlayerId)
            : null;

    public PromptPlayerChoice? PendingChoice() => world.PendingCommands().OfType<PromptPlayerChoice>()
        .FirstOrDefault(prompt => prompt.Choices.Count > 0);

    public bool SubmitChoice(PromptPlayerChoice prompt, int index) =>
        CanPresent && index >= 0 && index < prompt.Choices.Count &&
        world.PendingCommands().OfType<PromptPlayerChoice>().Any(command => command.CommandId == prompt.CommandId) &&
        GameWorld.Date() is { } date && world.Enqueue(new PlayerDecision(prompt.CommandId, index, date));

    public static string Render(LocalizedText text) => Plugin.Render(text);
}
