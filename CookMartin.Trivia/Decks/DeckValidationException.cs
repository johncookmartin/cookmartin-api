namespace CookMartin.Trivia.Decks;

public sealed class DeckValidationException(IReadOnlyList<string> errors) : Exception("Invalid deck")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
