using CookMartin.Trivia.Flow;

namespace CookMartin.Trivia.Tests;

public class GameFlowTests
{
    // Round 1: 1 title, 2-4 questions, 5 info. Round 2: 6 title, 7 question.
    private static readonly IReadOnlyList<SlideRef> Slides =
    [
        new(1, 1, false), new(2, 1, true), new(3, 1, true), new(4, 1, true), new(5, 1, false),
        new(6, 2, false), new(7, 2, true),
    ];

    private static readonly IReadOnlySet<int> None = new HashSet<int>();
    private static IReadOnlySet<int> Set(params int[] v) => new HashSet<int>(v);

    private static FlowState At(string phase, int pos, int? recap = null) => new(phase, pos, recap);

    [Fact]
    public void Lobby_Next_GoesToFirstSlide() =>
        Assert.Equal(At(GamePhase.Slides, 1), GameFlow.Next(GameFlow.Start(), Slides, None, None));

    [Fact]
    public void Next_WithinRound_Advances() =>
        Assert.Equal(At(GamePhase.Slides, 3), GameFlow.Next(At(GamePhase.Slides, 2), Slides, None, None));

    [Fact]
    public void Next_AtUnlockedRoundEnd_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GameFlow.Next(At(GamePhase.Slides, 5), Slides, None, None));
        Assert.Equal("Lock the round first", ex.Message);
    }

    [Fact]
    public void Next_WhenRoundLocked_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GameFlow.Next(At(GamePhase.Slides, 5), Slides, Set(1), None));
        Assert.Equal("Start the recap", ex.Message);
    }

    [Fact]
    public void Previous_WithinRound_GoesBack() =>
        Assert.Equal(At(GamePhase.Slides, 2), GameFlow.Previous(At(GamePhase.Slides, 3), Slides, None, None));

    [Fact]
    public void Previous_AtRoundStart_NoOp()
    {
        var s = At(GamePhase.Slides, 6);
        Assert.Equal(s, GameFlow.Previous(s, Slides, None, None));
    }

    [Theory]
    [InlineData(GamePhase.Lobby, 0)]
    [InlineData(GamePhase.Scoreboard, 5)]
    [InlineData(GamePhase.Final, 7)]
    public void Previous_InLobbyScoreboardOrFinal_NoOp(string phase, int pos)
    {
        var s = At(phase, pos);
        Assert.Equal(s, GameFlow.Previous(s, Slides, None, None));
    }

    [Fact]
    public void Next_InFinal_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GameFlow.Next(At(GamePhase.Final, 7), Slides, None, None));
        Assert.Equal("The game is over", ex.Message);
    }

    [Fact]
    public void StartRecap_RequiresLock()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GameFlow.StartRecap(At(GamePhase.Slides, 5), Slides, None, Set(2)));
        Assert.Equal("Lock the round first", ex.Message);
    }

    [Fact]
    public void StartRecap_OutsideSlides_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GameFlow.StartRecap(At(GamePhase.Scoreboard, 5), Slides, Set(1), Set(2)));
        Assert.Equal("Recap is only available during a round", ex.Message);
    }

    [Fact]
    public void StartRecap_SkipsUnshownQuestions()
    {
        var shown = Set(2, 3);
        var s = GameFlow.StartRecap(At(GamePhase.Slides, 5), Slides, Set(1), shown);
        Assert.Equal(At(GamePhase.Recap, 5, 2), s);
        s = GameFlow.Next(s, Slides, Set(1), shown);
        Assert.Equal(At(GamePhase.Recap, 5, 3), s);
        s = GameFlow.Next(s, Slides, Set(1), shown);
        Assert.Equal(At(GamePhase.Scoreboard, 5), s);
    }

    [Fact]
    public void Recap_Previous_GoesBackAndNoOpsAtFirst()
    {
        var shown = Set(2, 3);
        var s = At(GamePhase.Recap, 5, 3);
        s = GameFlow.Previous(s, Slides, Set(1), shown);
        Assert.Equal(At(GamePhase.Recap, 5, 2), s);
        Assert.Equal(s, GameFlow.Previous(s, Slides, Set(1), shown));
    }

    [Fact]
    public void StartRecap_NoShownQuestions_GoesToScoreboard() =>
        Assert.Equal(At(GamePhase.Scoreboard, 5), GameFlow.StartRecap(At(GamePhase.Slides, 5), Slides, Set(1), None));

    [Fact]
    public void ShowScoreboard_FromRecap_ClearsRecapPosition() =>
        Assert.Equal(At(GamePhase.Scoreboard, 5), GameFlow.ShowScoreboard(At(GamePhase.Recap, 5, 2)));

    [Fact]
    public void ShowScoreboard_FromLockedSlides_Works() =>
        Assert.Equal(At(GamePhase.Scoreboard, 5), GameFlow.ShowScoreboard(At(GamePhase.Slides, 5), Slides, Set(1)));

    [Fact]
    public void ShowScoreboard_FromUnlockedSlides_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => GameFlow.ShowScoreboard(At(GamePhase.Slides, 5), Slides, None));
        Assert.Equal("Lock the round first", ex.Message);
    }

    [Fact]
    public void Scoreboard_Next_GoesToNextRoundStart() =>
        Assert.Equal(At(GamePhase.Slides, 6), GameFlow.Next(At(GamePhase.Scoreboard, 5), Slides, Set(1), None));

    [Fact]
    public void Scoreboard_Next_AfterLastRound_IsFinal() =>
        Assert.Equal(GamePhase.Final, GameFlow.Next(At(GamePhase.Scoreboard, 7), Slides, Set(1, 2), None).Phase);

    [Theory]
    [InlineData(GamePhase.Lobby)]
    [InlineData(GamePhase.Slides)]
    [InlineData(GamePhase.Recap)]
    [InlineData(GamePhase.Scoreboard)]
    public void End_FromAnyPhase_IsFinal(string phase) =>
        Assert.Equal(GamePhase.Final, GameFlow.End(At(phase, 2, 2)).Phase);

    [Fact]
    public void CurrentRound_LobbyIsZero_ElseSlideRound()
    {
        Assert.Equal(0, GameFlow.CurrentRound(GameFlow.Start(), Slides));
        Assert.Equal(2, GameFlow.CurrentRound(At(GamePhase.Slides, 7), Slides));
    }
}
