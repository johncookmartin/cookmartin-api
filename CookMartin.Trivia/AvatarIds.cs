namespace CookMartin.Trivia;

public static class AvatarIds
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        "popcorn", "clapperboard", "film-reel", "ticket", "3d-glasses", "camera", "director-chair", "megaphone",
        "oscar-statue", "spotlight", "soda", "candy", "star", "projector", "marquee", "film-strip",
    };
}
