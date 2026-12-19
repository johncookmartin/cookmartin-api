using CookMartin.Data.Interfaces;
using CookMartin.Data.Models.Trivia;
using CookMartin.Data.SqlAccess.Trivia.Interfaces;

namespace CookMartin.Trivia.Tests.Fakes;

/// <summary>In-memory <see cref="ITriviaRepository"/> that mirrors the trivia procs' filtering and side effects.</summary>
internal sealed class FakeTriviaRepository : ITriviaRepository
{
    public List<DeckDto> Decks { get; } = [];
    public List<SlideDto> Slides { get; } = [];
    public List<GameDto> Games { get; } = [];
    public List<PlayerDto> Players { get; } = [];
    public List<(int GameId, AnswerDto Answer)> Answers { get; } = [];
    public HashSet<(int GameId, int Position)> Shown { get; } = [];
    public List<(int GameId, int RoundNumber)> Locks { get; } = [];

    private DateTime _clock = DateTime.UtcNow.AddHours(-1);

    public Task<int> CreateDeckAsync(IWriteDb writeDb, string title)
    {
        var deck = new DeckDto { DeckId = Decks.Count + 1, Title = title, CreatedDate = DateTime.UtcNow };
        Decks.Add(deck);
        return Task.FromResult(deck.DeckId);
    }

    public Task CreateSlideAsync(IWriteDb writeDb, SlideDto slide)
    {
        slide.SlideId = Slides.Count + 1;
        Slides.Add(slide);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<DeckDto>> GetDecksAsync() => Task.FromResult<IEnumerable<DeckDto>>(Decks.ToList());

    public Task<IEnumerable<SlideDto>> GetSlidesByDeckAsync(int deckId) =>
        Task.FromResult<IEnumerable<SlideDto>>(Slides.Where(s => s.DeckId == deckId).OrderBy(s => s.Position).ToList());

    public Task<int> CreateGameAsync(IWriteDb writeDb, int deckId)
    {
        if (Games.Any(g => g.IsActive)) throw new InvalidOperationException("A game is already active");
        _clock = _clock.AddMinutes(1);
        var game = new GameDto { GameId = Games.Count + 1, DeckId = deckId, Phase = "Lobby", IsActive = true, StartedDate = _clock };
        Games.Add(game);
        return Task.FromResult(game.GameId);
    }

    public Task<GameDto?> GetActiveGameAsync() => Task.FromResult(Copy(Games.FirstOrDefault(g => g.IsActive)));

    public Task<GameDto?> GetGameAsync(int gameId) => Task.FromResult(Copy(Games.FirstOrDefault(g => g.GameId == gameId)));

    public Task<IEnumerable<GameDto>> GetRecentGamesAsync(DateTime sinceUtc) =>
        Task.FromResult<IEnumerable<GameDto>>(Games.Where(g => g.StartedDate >= sinceUtc)
            .OrderByDescending(g => g.StartedDate).Select(g => Copy(g)!).ToList());

    public Task EndGameAsync(IWriteDb writeDb, int gameId)
    {
        var game = Game(gameId);
        game.Phase = "Final";
        game.IsActive = false;
        _clock = _clock.AddMinutes(1);
        game.EndedDate = _clock;
        return Task.CompletedTask;
    }

    public Task DismissGameAsync(IWriteDb writeDb, int gameId)
    {
        var game = Game(gameId);
        if (game.IsActive) throw new InvalidOperationException("End the game first");
        _clock = _clock.AddMinutes(1);
        game.DismissedDate = _clock;
        return Task.CompletedTask;
    }

    public int FlowWrites { get; private set; }

    /// <summary>Runs before each flow write's check, to simulate another host moving the game first.</summary>
    public Action<GameDto>? BeforeFlowWrite { get; set; }

    public Task UpdateGameFlowAsync(IWriteDb writeDb, int gameId, string expectedPhase, int expectedPosition,
        string phase, int currentPosition, int? recapPosition)
    {
        var game = Game(gameId);
        BeforeFlowWrite?.Invoke(game);
        if (game.Phase != expectedPhase || game.CurrentPosition != expectedPosition)
            throw new InvalidOperationException("The game moved on, try again");
        var round = Slides.FirstOrDefault(s => s.DeckId == game.DeckId && s.Position == currentPosition)?.RoundNumber;
        if (phase == "Slides" && !Shown.Contains((gameId, currentPosition)) && round is { } r && Locks.Contains((gameId, r)))
            throw new InvalidOperationException("The game moved on, try again");
        FlowWrites++;
        if (phase == "Slides") Shown.Add((gameId, currentPosition));
        if (game.CurrentPosition != currentPosition)
        {
            game.MediaCommand = null;
            game.MediaStatus = null;
        }
        game.Phase = phase;
        game.CurrentPosition = currentPosition;
        game.RecapPosition = recapPosition;
        return Task.CompletedTask;
    }

    public Task SetShowWinnersAsync(IWriteDb writeDb, int gameId, bool showWinners)
    {
        Game(gameId).ShowWinners = showWinners;
        return Task.CompletedTask;
    }

    public Task SetMediaCommandAsync(IWriteDb writeDb, int gameId, string command)
    {
        var game = Game(gameId);
        game.MediaCommand = command;
        game.MediaCommandSeq++;
        return Task.CompletedTask;
    }

    public Task SetMediaStatusAsync(IWriteDb writeDb, int gameId, int position, string status)
    {
        var game = Game(gameId);
        game.MediaStatus = status;
        game.MediaStatusPosition = position;
        return Task.CompletedTask;
    }

    public Task CreatePlayerAsync(IWriteDb writeDb, Guid playerId, string name, string avatar, Guid deviceToken)
    {
        if (Players.Any(p => !p.IsRemoved && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Duplicate name");
        _clock = _clock.AddMinutes(1);
        Players.Add(new PlayerDto { PlayerId = playerId, JoinedDate = _clock, Name = name, Avatar = avatar, DeviceToken = deviceToken });
        return Task.CompletedTask;
    }

    public Task<PlayerDto?> GetPlayerAsync(Guid playerId) => Task.FromResult(Players.FirstOrDefault(p => p.PlayerId == playerId));

    public Task<PlayerDto?> GetPlayerByNameAsync(string name) =>
        Task.FromResult(Players.FirstOrDefault(p => !p.IsRemoved && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task<IEnumerable<PlayerDto>> GetPlayersAsync() =>
        Task.FromResult<IEnumerable<PlayerDto>>(Players.Where(p => !p.IsRemoved).ToList());

    public Task RemovePlayerAsync(IWriteDb writeDb, Guid playerId)
    {
        Players.First(p => p.PlayerId == playerId).IsRemoved = true;
        return Task.CompletedTask;
    }

    public Task UpdatePlayerAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, string name, string avatar)
    {
        var player = Players.FirstOrDefault(p => p.PlayerId == playerId && p.DeviceToken == deviceToken && !p.IsRemoved)
            ?? throw new InvalidOperationException("PlayerNotFound");
        player.Name = name;
        player.Avatar = avatar;
        return Task.CompletedTask;
    }

    public Task RotateDeviceTokenAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, string avatar)
    {
        var player = Players.First(p => p.PlayerId == playerId);
        player.DeviceToken = deviceToken;
        player.Avatar = avatar;
        return Task.CompletedTask;
    }

    public Task UpsertAnswerAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, int slideId, string value)
    {
        var player = Players.First(p => p.PlayerId == playerId);
        if (player.IsRemoved) throw new InvalidOperationException("PlayerRemoved");
        if (player.DeviceToken != deviceToken) throw new InvalidOperationException("DeviceReplaced");
        var gameId = Games.Single(g => g.IsActive).GameId;
        var existing = Answers.FirstOrDefault(a => a.GameId == gameId && a.Answer.PlayerId == playerId && a.Answer.SlideId == slideId);
        if (existing.Answer is not null) existing.Answer.Value = value;
        else Answers.Add((gameId, new AnswerDto { PlayerId = playerId, SlideId = slideId, Value = value }));
        return Task.CompletedTask;
    }

    public Task<IEnumerable<AnswerDto>> GetAnswersAsync(int gameId) => Task.FromResult(ActiveAnswers(gameId));

    public Task<IEnumerable<AnswerDto>> GetAnswersAsync(IWriteDb writeDb, int gameId) => Task.FromResult(ActiveAnswers(gameId));

    public Task SetAutoGradeAsync(IWriteDb writeDb, Guid playerId, int gameId, int slideId, decimal autoPoints, bool isMatched)
    {
        var answer = Find(playerId, gameId, slideId);
        if (answer is not null)
        {
            answer.AutoPoints = autoPoints;
            answer.IsMatched = isMatched;
        }
        return Task.CompletedTask;
    }

    public Task SetOverrideGradeAsync(IWriteDb writeDb, Guid playerId, int gameId, int slideId, decimal? overridePoints)
    {
        var answer = Find(playerId, gameId, slideId);
        if (answer is not null) answer.OverridePoints = overridePoints;
        return Task.CompletedTask;
    }

    public Task<IEnumerable<int>> GetShownSlidesAsync(int gameId) =>
        Task.FromResult<IEnumerable<int>>(Shown.Where(s => s.GameId == gameId).Select(s => s.Position).ToList());

    /// <summary>Runs before each round lock's check, to simulate a move landing first.</summary>
    public Action<GameDto>? BeforeLockWrite { get; set; }

    public Task LockRoundAsync(IWriteDb writeDb, int gameId, int roundNumber, int expectedPosition)
    {
        var game = Game(gameId);
        BeforeLockWrite?.Invoke(game);
        if (!game.IsActive || game.Phase != "Slides" || game.CurrentPosition != expectedPosition)
            throw new InvalidOperationException("The game moved on, try again");
        if (Locks.Contains((gameId, roundNumber))) throw new InvalidOperationException("Round already locked");
        Locks.Add((gameId, roundNumber));
        return Task.CompletedTask;
    }

    public Task<IEnumerable<RoundLockDto>> GetRoundLocksAsync(int gameId) =>
        Task.FromResult<IEnumerable<RoundLockDto>>(Locks.Where(l => l.GameId == gameId)
            .Select(l => new RoundLockDto { RoundNumber = l.RoundNumber }).ToList());

    private GameDto Game(int gameId) => Games.First(g => g.GameId == gameId);

    private AnswerDto? Find(Guid playerId, int gameId, int slideId) =>
        Answers.FirstOrDefault(a => a.GameId == gameId && a.Answer.PlayerId == playerId && a.Answer.SlideId == slideId).Answer;

    private IEnumerable<AnswerDto> ActiveAnswers(int gameId) => Answers
        .Where(a => a.GameId == gameId && Players.Any(p => p.PlayerId == a.Answer.PlayerId && !p.IsRemoved))
        .Select(a => Copy(a.Answer))
        .ToList();

    private static GameDto? Copy(GameDto? g) => g is null ? null : new GameDto
    {
        GameId = g.GameId, DeckId = g.DeckId, Phase = g.Phase, CurrentPosition = g.CurrentPosition, RecapPosition = g.RecapPosition,
        ShowWinners = g.ShowWinners, IsActive = g.IsActive, MediaCommand = g.MediaCommand, MediaCommandSeq = g.MediaCommandSeq,
        MediaStatus = g.MediaStatus, MediaStatusPosition = g.MediaStatusPosition, StartedDate = g.StartedDate, EndedDate = g.EndedDate,
        DismissedDate = g.DismissedDate,
    };

    private static AnswerDto Copy(AnswerDto a) => new()
    {
        PlayerId = a.PlayerId, SlideId = a.SlideId, Value = a.Value, AutoPoints = a.AutoPoints, IsMatched = a.IsMatched,
        OverridePoints = a.OverridePoints, UpdatedDate = a.UpdatedDate,
    };
}

/// <summary>Runs the action directly, with no database.</summary>
internal sealed class PassThroughTransactionRunner : ITransactionRunner
{
    public Task ExecuteAsync(Func<IWriteDb, Task> action) => action(null!);

    public Task<T> ExecuteAsync<T>(Func<IWriteDb, Task<T>> action) => action(null!);
}
