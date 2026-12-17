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

    /// <summary>True when the answer equals the correct or an accepted answer, allowing one typo on candidates of 4+ characters.</summary>
    public static bool IsFreeTextMatch(string answer, string correct, IEnumerable<string> accepted)
    {
        var normalized = Normalize(answer);
        return accepted.Prepend(correct).Select(Normalize).Any(candidate =>
            normalized == candidate || (candidate.Length >= 4 && WithinOneEdit(normalized, candidate)));
    }

    private static bool WithinOneEdit(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1) return false;
        var (shorter, longer) = a.Length <= b.Length ? (a, b) : (b, a);
        var i = 0;
        while (i < shorter.Length && shorter[i] == longer[i]) i++;
        if (i == shorter.Length) return true;
        var skip = shorter.Length == longer.Length ? 1 : 0;
        return string.CompareOrdinal(shorter, i + skip, longer, i + 1, shorter.Length) == 0;
    }
}
