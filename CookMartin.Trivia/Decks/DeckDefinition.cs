using System.Text.Json.Serialization;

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
    [property: JsonConverter(typeof(ScalarStringListConverter))] List<string>? Options,
    [property: JsonConverter(typeof(ScalarStringConverter))] string? Answer,
    [property: JsonConverter(typeof(ScalarStringListConverter))] List<string>? Accept,
    decimal? Points);
