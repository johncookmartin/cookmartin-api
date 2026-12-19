using CookMartin.Trivia.Scoring;

namespace CookMartin.Trivia.Tests;

public class ScoreboardTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();

    private static readonly List<PlayerRef> Players =
    [
        new(A, "Ann", "a"),
        new(B, "Bob", "b"),
        new(C, "Cy", "c"),
    ];

    private static ScoredAnswer Ans(Guid p, int round, decimal pts) => new(p, round, pts);

    [Fact]
    public void Build_SortsByTotal_AndSharesRankOnTie()
    {
        var rows = Scoreboard.Build(Players, [Ans(C, 1, 3), Ans(B, 1, 5), Ans(A, 1, 5)], 1);
        Assert.Equal([A, B, C], rows.Select(r => r.PlayerId));
        Assert.Equal([1, 1, 3], rows.Select(r => r.Rank));
    }

    [Fact]
    public void Build_RoundPointsOnlyCountThatRound()
    {
        var rows = Scoreboard.Build(Players, [Ans(A, 1, 2), Ans(A, 2, 3)], 2);
        var a = rows.Single(r => r.PlayerId == A);
        Assert.Equal(3, a.RoundPoints);
        Assert.Equal(5, a.TotalPoints);
    }

    [Fact]
    public void Build_TotalIgnoresLaterRounds()
    {
        var rows = Scoreboard.Build(Players, [Ans(A, 1, 2), Ans(A, 3, 9)], 2);
        Assert.Equal(2, rows.Single(r => r.PlayerId == A).TotalPoints);
    }

    [Fact]
    public void Build_PlayerWithNoAnswers_HasZero()
    {
        var rows = Scoreboard.Build(Players, [Ans(A, 1, 2)], 1);
        var c = rows.Single(r => r.PlayerId == C);
        Assert.Equal(0, c.TotalPoints);
        Assert.Equal(0, c.RoundPoints);
    }

    [Fact]
    public void RoundWinners_TieGivesCoWinners()
    {
        var rows = Scoreboard.Build(Players, [Ans(A, 1, 4), Ans(B, 1, 4), Ans(C, 1, 1)], 1);
        Assert.Equal([A, B], Scoreboard.RoundWinners(rows).Select(r => r.PlayerId));
    }

    [Fact]
    public void RoundWinners_AllZero_NoWinner() =>
        Assert.Empty(Scoreboard.RoundWinners(Scoreboard.Build(Players, [], 1)));

    [Fact]
    public void GameWinners_ByTotal()
    {
        var rows = Scoreboard.Build(Players, [Ans(A, 1, 1), Ans(B, 1, 4), Ans(A, 2, 5)], 2);
        Assert.Equal([A], Scoreboard.GameWinners(rows).Select(r => r.PlayerId));
    }
}
