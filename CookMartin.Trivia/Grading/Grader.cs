namespace CookMartin.Trivia.Grading;

public sealed record QuestionKey(QuestionType Type, string Answer, IReadOnlyList<string> Accept, decimal Points);

public sealed record GradeResult(decimal Points, bool IsMatched);

public static class Grader
{
    /// <summary>Grades each submitted answer; only players present in the input get a result.</summary>
    public static IReadOnlyDictionary<Guid, GradeResult> GradeQuestion(
        QuestionKey question, IReadOnlyDictionary<Guid, string> answersByPlayer) =>
        question.Type == QuestionType.Number
            ? GradeNumber(question, answersByPlayer)
            : answersByPlayer.ToDictionary(p => p.Key, p => Award(question, IsMatch(question, p.Value)));

    private static bool IsMatch(QuestionKey q, string answer) => q.Type == QuestionType.FreeText
        ? AnswerMatcher.IsFreeTextMatch(answer, q.Answer, q.Accept)
        : string.Equals(answer.Trim(), q.Answer.Trim(), StringComparison.OrdinalIgnoreCase);

    private static GradeResult Award(QuestionKey q, bool matched) => new(matched ? q.Points : 0, matched);

    private static Dictionary<Guid, GradeResult> GradeNumber(QuestionKey q, IReadOnlyDictionary<Guid, string> answers)
    {
        var hasTarget = AnswerParsing.TryParseNumber(q.Answer, out var target);
        var distances = answers.ToDictionary(
            p => p.Key,
            p => hasTarget && AnswerParsing.TryParseNumber(p.Value, out var v) ? Distance(v, target) : null);
        var best = distances.Values.Where(d => d.HasValue).Min();
        return distances.ToDictionary(d => d.Key, d => Award(q, d.Value.HasValue && d.Value == best));
    }

    private static decimal? Distance(decimal a, decimal b)
    {
        try { return Math.Abs(a - b); }
        catch (OverflowException) { return null; }
    }
}
