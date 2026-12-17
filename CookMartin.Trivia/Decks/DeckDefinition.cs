namespace CookMartin.Trivia.Decks;

public sealed record DeckDefinition(string Title, List<RoundDefinition> Rounds);

public sealed record RoundDefinition(string Title, List<SlideDefinition> Slides);

public sealed record SlideDefinition(
    string Kind,
    string? Title,
    string? Text,
    string? PhotoUrl,
    string? VideoUrl,
    string? AudioUrl,
    string? Type,
    List<string>? Options,
    string? Answer,
    List<string>? Accept,
    decimal? Points);
