using CookMartin.Data.Interfaces;
using CookMartin.Data.Models.Trivia;

namespace CookMartin.Data.SqlAccess.Trivia.Interfaces;

public interface ITriviaRepository
{
    Task<int> CreateDeckAsync(IWriteDb writeDb, string title);
    Task CreateSlideAsync(IWriteDb writeDb, SlideDto slide);
    Task<IEnumerable<DeckDto>> GetDecksAsync();
    Task<IEnumerable<SlideDto>> GetSlidesByDeckAsync(int deckId);
    Task<int> CreateGameAsync(IWriteDb writeDb, int deckId);
    Task<GameDto?> GetActiveGameAsync();
    Task<GameDto?> GetGameAsync(int gameId);
    Task<IEnumerable<GameDto>> GetRecentGamesAsync(DateTime sinceUtc);
    Task EndGameAsync(IWriteDb writeDb, int gameId);
    /// <summary>Marks an ended game dismissed; SQL error 50022 while it is active.</summary>
    Task DismissGameAsync(IWriteDb writeDb, int gameId);
    /// <summary>Moves the game only if it is still at the expected phase and position; otherwise SQL error 50020.</summary>
    Task UpdateGameFlowAsync(IWriteDb writeDb, int gameId, string expectedPhase, int expectedPosition,
        string phase, int currentPosition, int? recapPosition);
    Task SetShowWinnersAsync(IWriteDb writeDb, int gameId, bool showWinners);
    Task SetMediaCommandAsync(IWriteDb writeDb, int gameId, string command);
    Task SetMediaStatusAsync(IWriteDb writeDb, int gameId, int position, string status);
    Task CreatePlayerAsync(IWriteDb writeDb, Guid playerId, string name, string avatar, Guid deviceToken);
    Task<PlayerDto?> GetPlayerAsync(Guid playerId);
    Task<PlayerDto?> GetPlayerByNameAsync(string name);
    Task<IEnumerable<PlayerDto>> GetPlayersAsync();
    Task RemovePlayerAsync(IWriteDb writeDb, Guid playerId);
    Task UpdatePlayerAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, string name, string avatar);
    Task RotateDeviceTokenAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, string avatar);
    Task UpsertAnswerAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, int slideId, string value);
    Task<IEnumerable<AnswerDto>> GetAnswersAsync(int gameId);
    Task<IEnumerable<AnswerDto>> GetAnswersAsync(IWriteDb writeDb, int gameId);
    Task SetAutoGradeAsync(IWriteDb writeDb, Guid playerId, int gameId, int slideId, decimal autoPoints, bool isMatched);
    Task SetOverrideGradeAsync(IWriteDb writeDb, Guid playerId, int gameId, int slideId, decimal? overridePoints);
    Task<IEnumerable<int>> GetShownSlidesAsync(int gameId);
    Task LockRoundAsync(IWriteDb writeDb, int gameId, int roundNumber, int expectedPosition);
    Task<IEnumerable<RoundLockDto>> GetRoundLocksAsync(int gameId);
}
