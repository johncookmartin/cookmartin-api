using CookMartin.Trivia.Decks;
using CookMartin.Trivia.Flow;
using CookMartin.Trivia.Services;
using CookMartin.Trivia.Tests.Fakes;

namespace CookMartin.Trivia.Tests;

public class TriviaServiceTests
{
    // Positions: 1 round title, 2 multiple choice, 3 number, 4 round title, 5 free text.
    private const int MultipleChoice = 2, Number = 3, FreeText = 5;

    private static readonly DeckDefinition Deck = new("Movies",
    [
        new RoundDefinition("Round 1",
        [
            new SlideDefinition("question", null, "Director?", null, null, null, "multipleChoice", ["A", "B"], "A", null, null),
            new SlideDefinition("question", null, "Year?", null, null, null, "number", null, "1975", null, 2),
        ]),
        new RoundDefinition("Round 2",
        [
            new SlideDefinition("question", null, "Shark film?", null, null, null, "freeText", null, "Jaws", null, 2),
        ]),
    ]);

    private readonly FakeTriviaRepository _repo = new();
    private readonly TriviaService _service;

    public TriviaServiceTests() => _service = new TriviaService(_repo, new PassThroughTransactionRunner());

    private async Task StartGameAsync() => await _service.StartGameAsync(await _service.ImportDeckAsync(Deck));

    private async Task<(Guid Id, Guid Token)> JoinAsync(string name)
    {
        var result = await _service.JoinAsync(name, "popcorn", false);
        return (result.PlayerId!.Value, result.DeviceToken!.Value);
    }

    private async Task AdvanceToAsync(int position)
    {
        while ((await _repo.GetActiveGameAsync())!.CurrentPosition < position || (await _repo.GetActiveGameAsync())!.Phase != GamePhase.Slides)
            await NextAsync();
    }

    /// <summary>The flow the host sees, as the host controls send it.</summary>
    private async Task<FlowState> FlowAsync() => (await _service.GetHostStateAsync()).Flow;

    private async Task NextAsync() => await _service.NextAsync(await FlowAsync());

    private async Task LockRoundAsync() => await _service.LockRoundAsync(await FlowAsync());

    private async Task StartRecapAsync() => await _service.StartRecapAsync(await FlowAsync());

    private async Task ShowScoreboardAsync() => await _service.ShowScoreboardAsync(await FlowAsync());

    private async Task EndGameAsync() => await _service.EndGameAsync(await FlowAsync());

    private Task AnswerAsync((Guid Id, Guid Token) player, int slideId, string value) =>
        _service.SaveAnswerAsync(player.Id, player.Token, slideId, value);

    /// <summary>Plays round 1 with Ann right on both questions and Bob wrong on both, then locks it.</summary>
    private async Task<((Guid Id, Guid Token) Ann, (Guid Id, Guid Token) Bob)> PlayLockedRoundOneAsync()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        var bob = await JoinAsync("Bob");
        await AdvanceToAsync(MultipleChoice);
        await AnswerAsync(ann, MultipleChoice, "A");
        await AnswerAsync(bob, MultipleChoice, "B");
        await AdvanceToAsync(Number);
        await AnswerAsync(ann, Number, "1975");
        await AnswerAsync(bob, Number, "2000");
        await LockRoundAsync();
        return (ann, bob);
    }

    // ---- Player profile ----

    [Fact]
    public async Task UpdatePlayer_ChangesNameAndAvatar()
    {
        var ann = await JoinAsync("Ann");

        await _service.UpdatePlayerAsync(ann.Id, ann.Token, "  Anna ", "star");

        var player = Assert.Single(_repo.Players);
        Assert.Equal("Anna", player.Name);
        Assert.Equal("star", player.Avatar);
    }

    [Fact]
    public async Task UpdatePlayer_NameTakenByAnotherPlayer_IsRejectedInAnyCase()
    {
        var ann = await JoinAsync("Ann");
        await JoinAsync("Bob");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdatePlayerAsync(ann.Id, ann.Token, "bOb", "popcorn"));

        Assert.Equal("That name is taken", ex.Message);
        Assert.Equal("Ann", _repo.Players[0].Name);
    }

    [Fact]
    public async Task UpdatePlayer_OwnNameInDifferentCase_IsAllowed()
    {
        var ann = await JoinAsync("Ann");

        await _service.UpdatePlayerAsync(ann.Id, ann.Token, "ANN", "popcorn");

        Assert.Equal("ANN", _repo.Players[0].Name);
    }

    [Fact]
    public async Task UpdatePlayer_NameOfRemovedPlayer_IsAllowed()
    {
        var ann = await JoinAsync("Ann");
        var bob = await JoinAsync("Bob");
        _repo.Players.First(p => p.PlayerId == bob.Id).IsRemoved = true;

        await _service.UpdatePlayerAsync(ann.Id, ann.Token, "Bob", "popcorn");

        Assert.Equal("Bob", _repo.Players[0].Name);
    }

    [Fact]
    public async Task UpdatePlayer_WrongDeviceToken_ChangesNothing()
    {
        var ann = await JoinAsync("Ann");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdatePlayerAsync(ann.Id, Guid.NewGuid(), "Anna", "star"));

        Assert.Equal("Ann", _repo.Players[0].Name);
    }

    [Theory]
    [InlineData("", "popcorn")]
    [InlineData("   ", "popcorn")]
    [InlineData("Anna", "nope")]
    public async Task UpdatePlayer_InvalidProfile_IsRejected(string name, string avatar)
    {
        var ann = await JoinAsync("Ann");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdatePlayerAsync(ann.Id, ann.Token, name, avatar));

        Assert.Equal("Ann", _repo.Players[0].Name);
    }

    [Fact]
    public async Task DisplayWithNoGame_ListsJoinedPlayers()
    {
        await JoinAsync("Ann");
        await JoinAsync("Bob");

        var display = await _service.GetDisplayStateAsync();

        Assert.Null(display.GameId);
        Assert.Equal(new[] { "Ann", "Bob" }, display.Players.Select(p => p.Name).OrderBy(n => n));
        Assert.All(display.Players, p => Assert.False(p.HasAnswered));
    }

    [Fact]
    public async Task StartGame_GoesStraightToFirstSlide()
    {
        await StartGameAsync();

        var display = await _service.GetDisplayStateAsync();

        Assert.Equal(GamePhase.Slides, display.Phase);
        Assert.Equal(1, display.Slide!.Position);
    }

    // ---- B1: ending a game ----

    [Fact]
    public async Task EndGame_DisplayShowsFinalStandings()
    {
        await PlayLockedRoundOneAsync();
        await EndGameAsync();

        var display = await _service.GetDisplayStateAsync();

        Assert.Equal(GamePhase.Final, display.Phase);
        Assert.True(display.Ended);
        Assert.NotNull(display.Scoreboard);
        Assert.Equal(new[] { "Ann", "Bob" }, display.Scoreboard.Select(r => r.Name));
        Assert.Equal(3, display.Scoreboard[0].TotalPoints);
        Assert.Equal("Ann", Assert.Single(display.Winners!).Name);
    }

    [Fact]
    public async Task EndGame_PlayerOfThatGame_GetsValidFinalState()
    {
        var (ann, _) = await PlayLockedRoundOneAsync();
        await EndGameAsync();

        var state = await _service.GetPlayerStateAsync(ann.Id, ann.Token);

        Assert.True(state.Valid);
        Assert.Equal(GamePhase.Final, state.Phase);
        Assert.Equal(1, state.Me!.Rank);
        Assert.Equal(3, state.Me.TotalPoints);
    }

    [Fact]
    public async Task ShowWinners_AfterGameEnded_DisplayCarriesBoard()
    {
        await PlayLockedRoundOneAsync();
        await EndGameAsync();

        await _service.SetShowWinnersAsync(true);
        var display = await _service.GetDisplayStateAsync();

        Assert.True(display.ShowWinners);
        Assert.NotNull(display.WinnersBoard);
        Assert.True(Assert.Single(display.WinnersBoard.Games).Ended);
    }

    [Fact]
    public async Task ShowWinners_DuringGame_MarksGameNotEnded()
    {
        await PlayLockedRoundOneAsync();

        await _service.SetShowWinnersAsync(true);
        var display = await _service.GetDisplayStateAsync();

        Assert.False(display.Ended);
        Assert.False(Assert.Single(display.WinnersBoard!.Games).Ended);
    }

    [Fact]
    public async Task EndGame_WritesFlowOnce()
    {
        await PlayLockedRoundOneAsync();
        var before = _repo.FlowWrites;

        await EndGameAsync();

        Assert.Equal(before, _repo.FlowWrites);
        Assert.Equal(GamePhase.Final, _repo.Games[0].Phase);
    }

    // ---- Back to the welcome screen ----

    [Fact]
    public async Task DismissGame_WhileActive_IsRefused()
    {
        await PlayLockedRoundOneAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DismissGameAsync());
        Assert.Null(_repo.Games[0].DismissedDate);
    }

    [Fact]
    public async Task DismissGame_WithNoGame_IsRefused()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DismissGameAsync());
    }

    [Fact]
    public async Task DismissedGame_IsNotCurrent_AndDisplayCarriesItsStandings()
    {
        var deckId = await _service.ImportDeckAsync(Deck);
        await _service.StartGameAsync(deckId);
        await EndGameAsync();
        await _service.StartGameAsync(deckId);
        var ann = await JoinAsync("Ann");
        var bob = await JoinAsync("Bob");
        await AdvanceToAsync(MultipleChoice);
        await AnswerAsync(ann, MultipleChoice, "A");
        await AnswerAsync(bob, MultipleChoice, "B");
        await LockRoundAsync();
        await EndGameAsync();

        await _service.DismissGameAsync();

        var display = await _service.GetDisplayStateAsync();
        Assert.Null(display.GameId);
        Assert.Null(display.Scoreboard);
        Assert.Equal(2, display.LastGame!.GameId);
        Assert.Equal(new[] { "Ann", "Bob" }, display.LastGame.Rows.Select(r => r.Name));
        Assert.Equal("Ann", Assert.Single(display.LastGame.Winners).Name);
        Assert.Null((await _service.GetHostStateAsync()).Display.GameId);
        var player = await _service.GetPlayerStateAsync(ann.Id, ann.Token);
        Assert.True(player.Valid);
        Assert.Null(player.GameId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SetShowWinnersAsync(true));
        Assert.Equal("Ann", Assert.Single((await _service.GetGameResultsAsync(2)).Winners).Name);
        Assert.Equal(2, (await _service.GetWinnersBoardAsync()).Games.Count);
    }

    [Fact]
    public async Task StartGame_AfterDismiss_IsCurrent_WithNoLastGame()
    {
        var deckId = await _service.ImportDeckAsync(Deck);
        await _service.StartGameAsync(deckId);
        await EndGameAsync();
        await _service.DismissGameAsync();

        var gameId = await _service.StartGameAsync(deckId);

        var display = await _service.GetDisplayStateAsync();
        Assert.Equal(gameId, display.GameId);
        Assert.Equal(GamePhase.Slides, display.Phase);
        Assert.Null(display.LastGame);
    }

    // ---- B5 and B8: answer validation ----

    [Fact]
    public async Task SaveAnswer_UnparseableNumber_IsRejected()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        await AdvanceToAsync(Number);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => AnswerAsync(ann, Number, "5-"));

        Assert.Equal("Enter a number", ex.Message);
        Assert.Empty(_repo.Answers);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveAnswer_EmptyNumber_ClearsAnswer(string cleared)
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        await AdvanceToAsync(Number);
        await AnswerAsync(ann, Number, "1975");

        await AnswerAsync(ann, Number, cleared);
        await LockRoundAsync();

        var answer = Assert.Single(_repo.Answers).Answer;
        Assert.Equal(cleared, answer.Value);
        Assert.Equal(0, answer.AutoPoints);
    }

    [Fact]
    public async Task ClearedAnswer_CountsAsNoAnswer_InTicksCountAndRecap()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        await AdvanceToAsync(Number);
        await AnswerAsync(ann, Number, "1975");
        await AnswerAsync(ann, Number, "");

        var host = await _service.GetHostStateAsync();
        Assert.Equal(0, host.AnsweredCount);
        Assert.False(Assert.Single(host.Display.Players).HasAnswered);

        await LockRoundAsync();
        await StartRecapAsync();
        await NextAsync();
        var recap = (await _service.GetPlayerStateAsync(ann.Id, ann.Token)).Recap!;
        Assert.Equal(Number, recap.Slide.SlideId);
        Assert.Equal("none", recap.Result);
    }

    [Fact]
    public async Task ClearedFreeText_HasNoGradingRow()
    {
        var (ann, _) = await PlayLockedRoundOneAsync();
        await StartRecapAsync();
        await ShowScoreboardAsync();
        await AdvanceToAsync(FreeText);
        await AnswerAsync(ann, FreeText, "Jaws");
        await AnswerAsync(ann, FreeText, "   ");

        await LockRoundAsync();

        Assert.Empty((await _service.GetHostStateAsync()).Grading);
    }

    [Fact]
    public async Task SaveAnswer_GroupedNumber_IsSaved()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        await AdvanceToAsync(Number);

        await AnswerAsync(ann, Number, "1,975");

        Assert.Equal("1,975", Assert.Single(_repo.Answers).Answer.Value);
    }

    [Fact]
    public async Task SaveAnswer_NullValue_IsRequired()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        await AdvanceToAsync(MultipleChoice);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => AnswerAsync(ann, MultipleChoice, null!));

        Assert.Equal("Answer is required", ex.Message);
    }

    // ---- B6: stale host actions ----

    [Fact]
    public async Task Next_AfterAnotherHostMoved_IsRejected_AndKeepsTheirMove()
    {
        await StartGameAsync();
        await AdvanceToAsync(MultipleChoice);
        _repo.BeforeFlowWrite = game => game.CurrentPosition = Number;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(NextAsync);

        Assert.Equal("The game moved on, try again", ex.Message);
        Assert.Equal(Number, _repo.Games[0].CurrentPosition);
    }

    [Fact]
    public async Task Next_WithStaleClientPosition_IsRejected()
    {
        await StartGameAsync();
        await AdvanceToAsync(MultipleChoice);
        var stale = await FlowAsync();
        await _service.NextAsync(stale);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.NextAsync(stale));

        Assert.Equal("The game moved on, try again", ex.Message);
        Assert.Equal(Number, _repo.Games[0].CurrentPosition);
    }

    [Fact]
    public async Task Next_DuringRecap_WithStaleClientRecapPosition_IsRejected()
    {
        await PlayLockedRoundOneAsync();
        await StartRecapAsync();
        var stale = await FlowAsync();
        await _service.NextAsync(stale);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.NextAsync(stale));

        Assert.Equal(GamePhase.Recap, _repo.Games[0].Phase);
        Assert.Equal(Number, _repo.Games[0].RecapPosition);
    }

    [Fact]
    public async Task EndGame_WithStaleClientPosition_IsRejected()
    {
        await StartGameAsync();
        var stale = await FlowAsync();
        await NextAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.EndGameAsync(stale));

        Assert.True(_repo.Games[0].IsActive);
    }

    // ---- Lock versus Next ----

    [Fact]
    public async Task LockCommitsBetweenNextReadAndWrite_NextIsRejected()
    {
        await StartGameAsync();
        await AdvanceToAsync(MultipleChoice);
        var flow = await FlowAsync();
        _repo.BeforeFlowWrite = _ =>
        {
            _repo.BeforeFlowWrite = null;
            _service.LockRoundAsync(flow).GetAwaiter().GetResult();
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.NextAsync(flow));

        Assert.Equal("The game moved on, try again", ex.Message);
        Assert.Contains((1, 1), _repo.Locks);
        Assert.Equal(MultipleChoice, _repo.Games[0].CurrentPosition);
        Assert.DoesNotContain((1, Number), _repo.Shown);
    }

    [Fact]
    public async Task NextCommitsBetweenLockReadAndWrite_LockIsRejected()
    {
        await StartGameAsync();
        await AdvanceToAsync(MultipleChoice);
        var flow = await FlowAsync();
        _repo.BeforeLockWrite = _ =>
        {
            _repo.BeforeLockWrite = null;
            _service.NextAsync(flow).GetAwaiter().GetResult();
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.LockRoundAsync(flow));

        Assert.Equal("The game moved on, try again", ex.Message);
        Assert.Empty(_repo.Locks);
        Assert.Equal(Number, _repo.Games[0].CurrentPosition);
    }

    [Fact]
    public async Task Previous_InLockedRound_ReturnsToShownSlide()
    {
        await PlayLockedRoundOneAsync();

        await _service.PreviousAsync(await FlowAsync());

        Assert.Equal(MultipleChoice, _repo.Games[0].CurrentPosition);
    }

    // ---- B7: removing a player regrades number questions ----

    [Fact]
    public async Task RemovePlayer_AfterLock_RegradesNumberQuestions()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        var bob = await JoinAsync("Bob");
        await AdvanceToAsync(Number);
        await AnswerAsync(ann, Number, "1980");
        await AnswerAsync(bob, Number, "1975");
        await LockRoundAsync();
        Assert.Equal(0, _repo.Answers.Single(a => a.Answer.PlayerId == ann.Id).Answer.AutoPoints);

        await _service.RemovePlayerAsync(bob.Id);

        var annAnswer = _repo.Answers.Single(a => a.Answer.PlayerId == ann.Id).Answer;
        Assert.Equal(2, annAnswer.AutoPoints);
        Assert.True(annAnswer.IsMatched);
    }

    // ---- Persistent players ----

    [Fact]
    public async Task Join_WithNoGame_IsValidAndWaiting()
    {
        var ann = await JoinAsync("Ann");

        var state = await _service.GetPlayerStateAsync(ann.Id, ann.Token);

        Assert.True(state.Valid);
        Assert.Null(state.GameId);
        Assert.Equal(GamePhase.Lobby, state.Phase);
    }

    [Fact]
    public async Task Join_AfterGameEnded_IsWaitingForNextGame()
    {
        await StartGameAsync();
        await EndGameAsync();
        var ann = await JoinAsync("Ann");

        var state = await _service.GetPlayerStateAsync(ann.Id, ann.Token);

        Assert.True(state.Valid);
        Assert.Null(state.GameId);
        Assert.Equal(GamePhase.Lobby, state.Phase);
    }

    [Fact]
    public async Task Join_ExistingNameInAnyGame_OffersRejoin()
    {
        await JoinAsync("Ann");
        await StartGameAsync();

        var result = await _service.JoinAsync("ann", "popcorn", false);

        Assert.Equal("NameExists", result.Outcome);
    }

    [Fact]
    public async Task PlayerFromEarlierGame_IsInNextGame_WithoutRejoining()
    {
        var ann = await JoinAsync("Ann");
        var deckId = await _service.ImportDeckAsync(Deck);
        await _service.StartGameAsync(deckId);
        await AdvanceToAsync(MultipleChoice);
        await AnswerAsync(ann, MultipleChoice, "A");
        await EndGameAsync();

        await _service.StartGameAsync(deckId);
        Assert.Equal(GamePhase.Slides, (await _service.GetPlayerStateAsync(ann.Id, ann.Token)).Phase);
        await AdvanceToAsync(MultipleChoice);
        await AnswerAsync(ann, MultipleChoice, "B");

        var state = await _service.GetPlayerStateAsync(ann.Id, ann.Token);
        Assert.True(state.Valid);
        Assert.Equal(2, state.GameId);
        Assert.Equal("B", Assert.Single(state.MyAnswers).Value);
        Assert.Equal("A", _repo.Answers.Single(a => a.GameId == 1).Answer.Value);
        Assert.Equal("Ann", Assert.Single((await _service.GetDisplayStateAsync()).Players).Name);
    }

    [Fact]
    public async Task RemovedPlayer_IsGoneFromLaterGames()
    {
        var ann = await JoinAsync("Ann");
        await JoinAsync("Bob");
        await StartGameAsync();
        await EndGameAsync();

        await _service.RemovePlayerAsync(ann.Id);
        await StartGameAsync();

        Assert.Equal("Bob", Assert.Single((await _service.GetDisplayStateAsync()).Players).Name);
        Assert.Equal("PlayerRemoved", (await _service.GetPlayerStateAsync(ann.Id, ann.Token)).InvalidReason);
        Assert.Equal("Joined", (await _service.JoinAsync("Ann", "popcorn", false)).Outcome);
    }

    // ---- B11: scoring views ----

    [Fact]
    public async Task Scoreboard_CountsLockedRoundsOnly()
    {
        var (ann, _) = await PlayLockedRoundOneAsync();
        await StartRecapAsync();
        await ShowScoreboardAsync();
        await AdvanceToAsync(FreeText);
        await AnswerAsync(ann, FreeText, "Jaws");
        _repo.Answers.Single(a => a.Answer.SlideId == FreeText).Answer.AutoPoints = 2;
        await EndGameAsync();

        var board = (await _service.GetDisplayStateAsync()).Scoreboard!;

        Assert.Equal(3, board.Single(r => r.PlayerId == ann.Id).TotalPoints);
    }

    [Fact]
    public async Task Recap_ShowsEachPlayersResult_AndTheCorrectCount()
    {
        await StartGameAsync();
        var ann = await JoinAsync("Ann");
        var bob = await JoinAsync("Bob");
        var cid = await JoinAsync("Cid");
        await AdvanceToAsync(MultipleChoice);
        await AnswerAsync(ann, MultipleChoice, "A");
        await AnswerAsync(bob, MultipleChoice, "B");
        await AdvanceToAsync(Number);
        await AnswerAsync(bob, Number, "1980");
        await AnswerAsync(ann, Number, "2000");
        await LockRoundAsync();
        await _service.OverrideGradeAsync(bob.Id, Number, 1);

        await StartRecapAsync();
        var display = await _service.GetDisplayStateAsync();
        Assert.Equal(MultipleChoice, display.Recap!.Slide.SlideId);
        Assert.Equal(1, display.Recap.CorrectCount);
        Assert.Equal("right", (await _service.GetPlayerStateAsync(ann.Id, ann.Token)).Recap!.Result);
        Assert.Equal("wrong", (await _service.GetPlayerStateAsync(bob.Id, bob.Token)).Recap!.Result);
        Assert.Equal("none", (await _service.GetPlayerStateAsync(cid.Id, cid.Token)).Recap!.Result);

        await NextAsync();
        var bobRecap = (await _service.GetPlayerStateAsync(bob.Id, bob.Token)).Recap!;
        Assert.Equal(Number, bobRecap.Slide.SlideId);
        Assert.Equal("partial", bobRecap.Result);
        Assert.Equal(1, bobRecap.Points);
        Assert.Equal(0, (await _service.GetDisplayStateAsync()).Recap!.CorrectCount);
    }
}
