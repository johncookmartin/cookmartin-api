using System.Globalization;
using System.Text.RegularExpressions;

namespace CookMartin.Trivia.Grading;

public static partial class AnswerParsing
{
    /// <summary>Parses an optional leading '-', digits with optional thousands commas, and an optional '.' fraction; spaces are ignored.</summary>
    public static bool TryParseNumber(string? raw, out decimal value)
    {
        value = 0;
        var compact = raw?.Trim().Replace(" ", "") ?? "";
        return NumberPattern().IsMatch(compact)
            && decimal.TryParse(compact.Replace(",", ""), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out value);
    }

    [GeneratedRegex(@"^-?([0-9]{1,3}(,[0-9]{3})+|[0-9]+)(\.[0-9]+)?$")]
    private static partial Regex NumberPattern();
}
