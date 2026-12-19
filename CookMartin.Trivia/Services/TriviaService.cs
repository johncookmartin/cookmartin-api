using System.Text.Json;
using CookMartin.Data.Interfaces;
using CookMartin.Data.Models.Trivia;
using CookMartin.Data.SqlAccess.Trivia.Interfaces;
using CookMartin.Trivia.Decks;
using CookMartin.Trivia.Flow;
using CookMartin.Trivia.Grading;
using CookMartin.Trivia.Scoring;
using CookMartin.Trivia.Services.Interfaces;

namespace CookMartin.Trivia.Services;

public class TriviaService : ITriviaService
{
    private const int MaxNameLength = 40;
    private const int MaxAnswerLength = 500;
    private const string MovedOn = "The game moved on, try again";
    private static readonly HashSet<string> MediaCommands = ["play", "pause", "replay"];
    private static readonly HashSet<string> MediaStatuses = ["loading", "ready", "playing", "failed"];
    private static readonly TimeSpan RecentWindow = TimeSpan.FromHours(24);

    private readonly ITriviaRepository _repository;
    private readonly ITransactionRunner _transactionRunner;

    public TriviaService(ITriviaRepository repository, ITransactionRunner transactionRunner)
    {
        _repository = repository;
        _transactionRunner = transactionRunner;
    }

    // ---- Host ----

    public async Task<int> ImportDeckAsync(DeckDefinition deck)
    {
        var errors = NullErrors(deck);
        if (errors.Count == 0) errors = DeckValidator.Validate(deck);
        if (errors.Count > 0) throw new DeckValidationException(errors);

        return await _transactionRunner.ExecuteAsync(async writeDb =>
        {
            var deckId = await _repository.CreateDeckAsync(writeDb, deck.Title);
            var position = 0;
            for (var r = 0; r < deck.Rounds.Count; r++)
            {
                var round = deck.Rounds[r];
                await _repository.CreateSlideAsync(writeDb, new SlideDto
                {
                    DeckId = deckId, Position = ++position, RoundNumber = r + 1, Kind = GameSnapshot.RoundTitleKind, Title = round.Title,
                });
                foreach (var slide in round.Slides)
                    await _repository.CreateSlideAsync(writeDb, ToSlideDto(slide, deckId, ++position, r + 1));
            }
            return deckId;
        });
    }

    public async Task<IEnumerable<DeckDto>> GetDecksAsync()
    {
        return await _repository.GetDecksAsync();
    }

    public async Task<int> StartGameAsync(int deckId)
    {
        if ((await _repository.GetDecksAsync()).All(d => d.DeckId != deckId)) throw new ArgumentException("Deck not found");
        var gameId = await _transactionRunner.ExecuteAsync(writeDb => _repository.CreateGameAsync(writeDb, deckId));
        await NextAsync(GameFlow.Start());
        return gameId;
    }

    public Task NextAsync(FlowState expected) => MoveAsync(expected, s => GameFlow.Next(s.Flow, s.SlideRefs, s.Locked, s.Shown));

    public Task PreviousAsync(FlowState expected) => MoveAsync(expected, s => GameFlow.Previous(s.Flow, s.SlideRefs, s.Shown));

    public Task StartRecapAsync(FlowState expected) => MoveAsync(expected, s => GameFlow.StartRecap(s.Flow, s.SlideRefs, s.Locked, s.Shown));

    public Task ShowScoreboardAsync(FlowState expected) => MoveAsync(expected, s => GameFlow.ShowScoreboard(s.Flow, s.SlideRefs, s.Locked));

    public async Task LockRoundAsync(FlowState expected)
    {
        var snapshot = await LoadActiveAsync();
        EnsureAt(snapshot.Game, expected);
        var round = snapshot.CurrentRound;
        if (snapshot.Game.Phase != GamePhase.Slides || round == 0)
            throw new InvalidOperationException("Locking is only available during a round");

        var questions = snapshot.ShownQuestions.Where(s => s.RoundNumber == round).ToList();

        await _transactionRunner.ExecuteAsync(async writeDb =>
        {
            await _repository.LockRoundAsync(writeDb, snapshot.Game.GameId, round, snapshot.Game.CurrentPosition);
            await AutoGradeAsync(writeDb, snapshot.Game.GameId, questions);
        });
    }

    public async Task SetShowWinnersAsync(bool show)
    {
        var game = await GetCurrentGameAsync() ?? throw new InvalidOperationException("No game to show winners for");
        await _transactionRunner.ExecuteAsync(writeDb => _repository.SetShowWinnersAsync(writeDb, game.GameId, show));
    }

    public async Task EndGameAsync(FlowState expected)
    {
        var game = await GetActiveGameOrThrowAsync();
        EnsureAt(game, expected);
        await _transactionRunner.ExecuteAsync(writeDb => _repository.EndGameAsync(writeDb, game.GameId));
    }

    public async Task DismissGameAsync()
    {
        var game = await GetCurrentGameAsync() ?? throw new InvalidOperationException("No game to dismiss");
        if (game.IsActive) throw new InvalidOperationException("End the game first");
        await _transactionRunner.ExecuteAsync(writeDb => _repository.DismissGameAsync(writeDb, game.GameId));
    }

    public async Task SetMediaCommandAsync(string command)
    {
        if (!MediaCommands.Contains(command)) throw new ArgumentException("Command must be play, pause or replay");
        var game = await GetActiveGameOrThrowAsync();
        await _transactionRunner.ExecuteAsync(writeDb => _repository.SetMediaCommandAsync(writeDb, game.GameId, command));
    }

    public async Task OverrideGradeAsync(Guid playerId, int slideId, decimal points)
    {
        var snapshot = await LoadActiveAsync();
        var slide = snapshot.SlideById(slideId);
        if (slide is null || !snapshot.Locked.Contains(slide.RoundNumber))
            throw new InvalidOperationException("Only answers in a locked round of the current game can be overridden");
        await _transactionRunner.ExecuteAsync(writeDb => _repository.SetOverrideGradeAsync(writeDb, playerId, snapshot.Game.GameId, slideId, points));
    }

    public async Task RemovePlayerAsync(Guid playerId)
    {
        var game = await _repository.GetActiveGameAsync();
        var snapshot = game is null ? null : await GameSnapshot.LoadAsync(_repository, game);
        var lockedNumberQuestions = snapshot?.ShownQuestions
            .Where(s => snapshot.Locked.Contains(s.RoundNumber) && GameSnapshot.TypeOf(s) == QuestionType.Number)
            .ToList() ?? [];
        await _transactionRunner.ExecuteAsync(async writeDb =>
        {
            await _repository.RemovePlayerAsync(writeDb, playerId);
            if (snapshot is not null) await AutoGradeAsync(writeDb, snapshot.Game.GameId, lockedNumberQuestions);
        });
    }

    public async Task<HostState> GetHostStateAsync()
    {
        var game = await GetCurrentGameAsync();
        if (game is null) return new HostState(GameSnapshot.EmptyDisplay, null, 0, false, [], GameFlow.Start());
        var snapshot = await GameSnapshot.LoadAsync(_repository, game);
        return snapshot.Host(game.ShowWinners ? await GetWinnersBoardAsync() : null);
    }

    // ---- Display ----

    public async Task<DisplayState> GetDisplayStateAsync()
    {
        var game = await GetCurrentGameAsync();
        if (game is null)
        {
            var players = await _repository.GetPlayersAsync();
            return GameSnapshot.EmptyDisplay with
            {
                Players = players.Select(p => new PlayerTick(p.PlayerId, p.Name, p.Avatar, false)).ToList(),
                LastGame = await GetLastGameResultsAsync(),
            };
        }
        var snapshot = await GameSnapshot.LoadAsync(_repository, game);
        return snapshot.Display(game.ShowWinners ? await GetWinnersBoardAsync() : null);
    }

    public async Task SetMediaStatusAsync(int position, string status)
    {
        if (!MediaStatuses.Contains(status)) throw new ArgumentException("Status must be loading, ready, playing or failed");
        var game = await GetActiveGameOrThrowAsync();
        await _transactionRunner.ExecuteAsync(writeDb => _repository.SetMediaStatusAsync(writeDb, game.GameId, position, status));
    }

    // ---- Player ----

    private static string ValidateProfile(string name, string avatar)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length is 0 or > MaxNameLength) throw new ArgumentException($"Name must be 1 to {MaxNameLength} characters");
        if (avatar is null || !AvatarIds.All.Contains(avatar)) throw new ArgumentException("Unknown avatar");
        return trimmed;
    }

    public async Task UpdatePlayerAsync(Guid playerId, Guid deviceToken, string name, string avatar)
    {
        var trimmed = ValidateProfile(name, avatar);
        var taken = await _repository.GetPlayerByNameAsync(trimmed);
        if (taken is not null && taken.PlayerId != playerId) throw new InvalidOperationException("That name is taken");
        await _transactionRunner.ExecuteAsync(writeDb =>
            _repository.UpdatePlayerAsync(writeDb, playerId, deviceToken, trimmed, avatar));
    }

    public async Task<JoinResult> JoinAsync(string name, string avatar, bool confirmRejoin)
    {
        var trimmed = ValidateProfile(name, avatar);

        var existing = await _repository.GetPlayerByNameAsync(trimmed);
        var deviceToken = Guid.NewGuid();

        if (existing is not null)
        {
            if (!confirmRejoin) return new JoinResult("NameExists", null, null);
            await _transactionRunner.ExecuteAsync(writeDb =>
                _repository.RotateDeviceTokenAsync(writeDb, existing.PlayerId, deviceToken, avatar));
            return new JoinResult("Rejoined", existing.PlayerId, deviceToken);
        }

        var playerId = Guid.NewGuid();
        await _transactionRunner.ExecuteAsync(writeDb =>
            _repository.CreatePlayerAsync(writeDb, playerId, trimmed, avatar, deviceToken));
        return new JoinResult("Joined", playerId, deviceToken);
    }

    public async Task SaveAnswerAsync(Guid playerId, Guid deviceToken, int slideId, string value)
    {
        if (value is null) throw new ArgumentException("Answer is required");
        if (value.Length > MaxAnswerLength) throw new ArgumentException($"Answer must be at most {MaxAnswerLength} characters");
        var game = await GetActiveGameOrThrowAsync();
        var slides = (await _repository.GetSlidesByDeckAsync(game.DeckId)).ToList();
        var slide = slides.FirstOrDefault(s => s.SlideId == slideId);
        var current = slides.FirstOrDefault(s => s.Position == game.CurrentPosition);
        if (slide is null || current is null || slide.RoundNumber != current.RoundNumber)
            throw new InvalidOperationException("Question is not in the current round");
        if (GameSnapshot.TypeOf(slide) == QuestionType.Number && !string.IsNullOrWhiteSpace(value) && !AnswerParsing.TryParseNumber(value, out _))
            throw new ArgumentException("Enter a number");
        await _transactionRunner.ExecuteAsync(writeDb =>
            _repository.UpsertAnswerAsync(writeDb, playerId, deviceToken, slideId, value));
    }

    public async Task<PlayerState> GetPlayerStateAsync(Guid playerId, Guid deviceToken)
    {
        var game = await GetCurrentGameAsync();
        var player = await _repository.GetPlayerAsync(playerId);
        if (player is null || player.IsRemoved) return Invalid(game?.GameId, game?.Phase ?? GamePhase.Lobby, "PlayerRemoved");
        if (player.DeviceToken != deviceToken) return Invalid(game?.GameId, game?.Phase ?? GamePhase.Lobby, "DeviceReplaced");
        if (game is null || player.JoinedDate > game.EndedDate) return new PlayerState(null, GamePhase.Lobby, true, null, null, [], [], false, null, null);

        var snapshot = await GameSnapshot.LoadAsync(_repository, game);
        return snapshot.Player(playerId);
    }

    // ---- Public ----

    public async Task<FinalResults> GetGameResultsAsync(int gameId)
    {
        var game = await _repository.GetGameAsync(gameId) ?? throw new ArgumentException("Game not found");
        var snapshot = await GameSnapshot.LoadAsync(_repository, game);
        var rows = snapshot.FinalBoard();
        return new FinalResults(game.GameId, await DeckTitleAsync(game.DeckId), rows, Scoreboard.GameWinners(rows));
    }

    public async Task<WinnersBoard> GetWinnersBoardAsync()
    {
        var games = await _repository.GetRecentGamesAsync(DateTime.UtcNow - RecentWindow);
        var titles = (await _repository.GetDecksAsync()).ToDictionary(d => d.DeckId, d => d.Title);
        var winners = new List<GameWinners>();
        foreach (var game in games)
        {
            var snapshot = await GameSnapshot.LoadAsync(_repository, game);
            winners.Add(snapshot.Winners(titles.GetValueOrDefault(game.DeckId, "")));
        }
        return new WinnersBoard(winners);
    }

    // ---- Helpers ----

    /// <summary>The active game, else the most recent game started in the last 24 hours unless the host dismissed it.</summary>
    private async Task<GameDto?> GetCurrentGameAsync()
    {
        var active = await _repository.GetActiveGameAsync();
        if (active is not null) return active;
        var latest = (await _repository.GetRecentGamesAsync(DateTime.UtcNow - RecentWindow)).FirstOrDefault();
        return latest?.DismissedDate is null ? latest : null;
    }

    /// <summary>Final results of the most recent ended game of the last 24 hours, or null.</summary>
    private async Task<FinalResults?> GetLastGameResultsAsync()
    {
        var last = (await _repository.GetRecentGamesAsync(DateTime.UtcNow - RecentWindow)).FirstOrDefault(g => !g.IsActive);
        return last is null ? null : await GetGameResultsAsync(last.GameId);
    }

    private async Task<GameDto> GetActiveGameOrThrowAsync() =>
        await _repository.GetActiveGameAsync() ?? throw new InvalidOperationException("No active game");

    private async Task<GameSnapshot> LoadActiveAsync() =>
        await GameSnapshot.LoadAsync(_repository, await GetActiveGameOrThrowAsync());

    /// <summary>Throws the moved-on conflict unless the game is at the flow the client last saw.</summary>
    private static void EnsureAt(GameDto game, FlowState expected)
    {
        if (new FlowState(game.Phase, game.CurrentPosition, game.RecapPosition) != expected)
            throw new InvalidOperationException(MovedOn);
    }

    private async Task MoveAsync(FlowState expected, Func<GameSnapshot, FlowState> move)
    {
        var snapshot = await LoadActiveAsync();
        EnsureAt(snapshot.Game, expected);
        var next = move(snapshot);
        await _transactionRunner.ExecuteAsync(writeDb =>
            _repository.UpdateGameFlowAsync(writeDb, snapshot.Game.GameId, snapshot.Game.Phase, snapshot.Game.CurrentPosition,
                next.Phase, next.CurrentPosition, next.RecapPosition));
    }

    private async Task AutoGradeAsync(IWriteDb writeDb, int gameId, IReadOnlyList<SlideDto> questions)
    {
        var answers = (await _repository.GetAnswersAsync(writeDb, gameId)).ToList();
        foreach (var slide in questions)
        {
            var grades = Grader.GradeQuestion(GameSnapshot.ToQuestionKey(slide),
                answers.Where(a => a.SlideId == slide.SlideId).ToDictionary(a => a.PlayerId, a => a.Value));
            foreach (var (playerId, grade) in grades)
                await _repository.SetAutoGradeAsync(writeDb, playerId, gameId, slide.SlideId, grade.Points, grade.IsMatched);
        }
    }

    private async Task<string> DeckTitleAsync(int deckId) =>
        (await _repository.GetDecksAsync()).FirstOrDefault(d => d.DeckId == deckId)?.Title ?? "";

    private static PlayerState Invalid(int? gameId, string phase, string reason) =>
        new(gameId, phase, false, reason, null, [], [], false, null, null);

    private static SlideDto ToSlideDto(SlideDefinition slide, int deckId, int position, int roundNumber)
    {
        var isQuestion = slide.Kind == DeckValidator.QuestionKind;
        return new SlideDto
        {
            DeckId = deckId,
            Position = position,
            RoundNumber = roundNumber,
            Kind = slide.Kind,
            Title = slide.Title,
            Text = slide.Text,
            PhotoUrl = slide.PhotoUrl,
            VideoUrl = slide.VideoUrl,
            AudioUrl = slide.AudioUrl,
            QuestionType = isQuestion ? slide.Type : null,
            OptionsJson = isQuestion && slide.Options is not null ? JsonSerializer.Serialize(slide.Options) : null,
            Answer = isQuestion ? slide.Answer : null,
            AcceptJson = isQuestion && slide.Accept is not null ? JsonSerializer.Serialize(slide.Accept) : null,
            Points = isQuestion ? slide.Points ?? 1 : null,
        };
    }

    private static IReadOnlyList<string> NullErrors(DeckDefinition deck)
    {
        var errors = new List<string>();
        if (deck.Title is null) errors.Add("title: required");
        if (deck.Rounds is null)
        {
            errors.Add("rounds: required");
            return errors;
        }
        for (var r = 0; r < deck.Rounds.Count; r++)
        {
            var round = deck.Rounds[r];
            if (round is null) errors.Add($"rounds[{r}]: required");
            else if (round.Slides is null) errors.Add($"rounds[{r}].slides: required");
            else
                for (var s = 0; s < round.Slides.Count; s++)
                    if (round.Slides[s] is null) errors.Add($"rounds[{r}].slides[{s}]: required");
        }
        return errors;
    }
}
