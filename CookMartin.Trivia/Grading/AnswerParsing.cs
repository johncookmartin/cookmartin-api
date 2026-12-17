using System.Globalization;

namespace CookMartin.Trivia.Grading;

public static class AnswerParsing
{
    /// <summary>Parses a number after stripping commas and spaces.</summary>
    public static bool TryParseNumber(string? raw, out decimal value) =>
        decimal.TryParse(
            raw?.Trim().Replace(",", "").Replace(" ", ""),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out value);
}
