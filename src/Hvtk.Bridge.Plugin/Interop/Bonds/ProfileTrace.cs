namespace Hvtk.Bridge.Game.Interop.Bonds;

// Local worksheet predictions from the surveyed profile and transition branches.
// Never used to infer a relationship, filter a wire observation or execute a command.
internal static class ProfileTrace
{
    public static int? FriendshipCap(int stage, int level, bool bonus) =>
        stage is >= 0 and <= 6 && level is >= 0 and <= 4
            ? (level switch { 3 => 700, 4 => 800, _ => 600 }) + (bonus ? 100 : 0)
            : null;

    public static string FriendshipCondition(int stage, bool sameGender, bool sincere,
        bool likesFriends, bool cautious)
    {
        var adjustment = sincere ? 50 : 0;
        var entry = (sameGender ? 300 : 400) + adjustment + (likesFriends ? -50 : cautious ? 100 : 0);
        return stage switch
        {
            0 => $"up:total>{entry}",
            1 or 2 => $"up:favor>200,total>{700 + adjustment} down:total<150",
            3 => $"up:favor>400,total>{1000 + adjustment} down:total<400",
            4 => $"up:favor>400,total>{1000 + adjustment} down:total<500",
            _ => "not-surveyed",
        };
    }
}
