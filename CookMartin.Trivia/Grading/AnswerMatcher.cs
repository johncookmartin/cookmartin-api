using System.Text;

namespace CookMartin.Trivia.Grading;

public static class AnswerMatcher
{
    private static readonly string[] Articles = ["the ", "a ", "an "];

    /// <summary>Lowercases, drops punctuation, collapses whitespace and strips one leading article.</summary>
    public static string Normalize(string s)
    {
        var kept = new StringBuilder();
        foreach (var c in s.ToLowerInvariant())
            if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)) kept.Append(c);
        var text = string.Join(' ', kept.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        foreach (var article in Articles)
            if (text.StartsWith(article, StringComparison.Ordinal)) return text[article.Length..];
        return text;
    }

    /// <summary>True when the normalized answer equals the normalized correct or an accepted answer.</summary>
    public static bool IsFreeTextMatch(string answer, string correct, IEnumerable<string> accepted)
    {
        var normalized = Normalize(answer);
        return accepted.Prepend(correct).Any(candidate => Normalize(candidate) == normalized);
    }
}
