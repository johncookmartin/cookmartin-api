using CookMartin.Trivia.Grading;

namespace CookMartin.Trivia.Tests;

public class GraderTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();

    private static QuestionKey Key(QuestionType type, string answer, decimal points = 1, params string[] accept) =>
        new(type, answer, accept, points);

    [Fact]
    public void Normalize_StripsCasePunctuationAndLeadingArticle()
    {
        Assert.Equal("lord of the rings", AnswerMatcher.Normalize("The Lord of the Rings!"));
        Assert.Equal("quiet place", AnswerMatcher.Normalize("  A  Quiet Place "));
        Assert.Equal("officer", AnswerMatcher.Normalize("An Officer..."));
    }

    [Fact]
    public void FreeText_MatchesAcceptedAlternative() =>
        Assert.True(AnswerMatcher.IsFreeTextMatch("lotr", "The Fellowship of the Ring", ["LOTR"]));

    [Fact]
    public void FreeText_OneCharTypo_Matches()
    {
        Assert.True(AnswerMatcher.IsFreeTextMatch("Fellowship of the Rin", "The Fellowship of the Ring", []));
        Assert.True(AnswerMatcher.IsFreeTextMatch("Fellowship of the Rong", "The Fellowship of the Ring", []));
    }

    [Fact]
    public void FreeText_TwoCharTypo_DoesNotMatch() =>
        Assert.False(AnswerMatcher.IsFreeTextMatch("Fellowship of the Rxxg", "The Fellowship of the Ring", []));

    [Fact]
    public void FreeText_ShortAnswers_RequireExactMatch()
    {
        Assert.False(AnswerMatcher.IsFreeTextMatch("Us", "Up", []));
        Assert.True(AnswerMatcher.IsFreeTextMatch("up", "Up", []));
    }

    [Fact]
    public void MultipleChoice_CaseInsensitiveExact()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.MultipleChoice, "Spielberg"),
            new Dictionary<Guid, string> { [A] = "spielberg", [B] = "Lucas" });
        Assert.Equal(new GradeResult(1, true), result[A]);
        Assert.Equal(new GradeResult(0, false), result[B]);
    }

    [Fact]
    public void TrueFalse_Grades()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.TrueFalse, "True"),
            new Dictionary<Guid, string> { [A] = "true", [B] = "false" });
        Assert.Equal(new GradeResult(1, true), result[A]);
        Assert.Equal(new GradeResult(0, false), result[B]);
    }

    [Fact]
    public void FreeText_MatchGetsFullPoints_NonMatchGetsZero()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.FreeText, "Jaws", 2),
            new Dictionary<Guid, string> { [A] = "jaws", [B] = "Alien" });
        Assert.Equal(new GradeResult(2, true), result[A]);
        Assert.Equal(new GradeResult(0, false), result[B]);
    }

    [Fact]
    public void Number_ClosestTakesAll()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.Number, "1975", 2),
            new Dictionary<Guid, string> { [A] = "1970", [B] = "1980", [C] = "1990" });
        Assert.Equal(2, result[A].Points);
        Assert.Equal(2, result[B].Points);
        Assert.Equal(0, result[C].Points);
    }

    [Fact]
    public void Number_ExactBeatsNear()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.Number, "1975", 2),
            new Dictionary<Guid, string> { [A] = "1975", [B] = "1976" });
        Assert.Equal(2, result[A].Points);
        Assert.Equal(0, result[B].Points);
    }

    [Fact]
    public void Number_ParsesCommasAndWhitespace()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.Number, "1975", 2),
            new Dictionary<Guid, string> { [A] = " 1,975 " });
        Assert.Equal(new GradeResult(2, true), result[A]);
    }

    [Fact]
    public void Number_UnparseableAnswer_ScoresZero_AndDoesNotBlockOthers()
    {
        var result = Grader.GradeQuestion(
            Key(QuestionType.Number, "1975", 2),
            new Dictionary<Guid, string> { [A] = "ten", [B] = "1900" });
        Assert.Equal(new GradeResult(0, false), result[A]);
        Assert.Equal(new GradeResult(2, true), result[B]);
    }

    [Fact]
    public void Number_NoAnswers_ReturnsEmpty() =>
        Assert.Empty(Grader.GradeQuestion(Key(QuestionType.Number, "1975", 2), new Dictionary<Guid, string>()));
}
