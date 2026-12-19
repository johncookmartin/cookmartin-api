using System.Data;
using CookMartin.Data.Interfaces;
using CookMartin.Data.Models.Trivia;
using CookMartin.Data.SqlAccess.Trivia.Interfaces;
using Dapper;

namespace CookMartin.Data.SqlAccess.Trivia;

public class TriviaRepository : ITriviaRepository
{
    private readonly IReadDb _readDb;

    public TriviaRepository(IReadDb readDb)
    {
        _readDb = readDb;
    }

    public async Task<int> CreateDeckAsync(IWriteDb writeDb, string title)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@Title", title);
        parameters.Add("@DeckId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await writeDb.ExecuteAsync("trivia.stp_CreateDeck", parameters);

        return parameters.Get<int>("@DeckId");
    }

    public async Task CreateSlideAsync(IWriteDb writeDb, SlideDto slide)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@DeckId",       slide.DeckId);
        parameters.Add("@Position",     slide.Position);
        parameters.Add("@RoundNumber",  slide.RoundNumber);
        parameters.Add("@Kind",         slide.Kind);
        parameters.Add("@Title",        slide.Title);
        parameters.Add("@Text",         slide.Text);
        parameters.Add("@PhotoUrl",     slide.PhotoUrl);
        parameters.Add("@VideoUrl",     slide.VideoUrl);
        parameters.Add("@AudioUrl",     slide.AudioUrl);
        parameters.Add("@QuestionType", slide.QuestionType);
        parameters.Add("@OptionsJson",  slide.OptionsJson);
        parameters.Add("@Answer",       slide.Answer);
        parameters.Add("@AcceptJson",   slide.AcceptJson);
        parameters.Add("@Points",       slide.Points);

        await writeDb.ExecuteAsync("trivia.stp_CreateSlide", parameters);
    }

    public async Task<IEnumerable<DeckDto>> GetDecksAsync()
    {
        return await _readDb.QueryAsync<DeckDto, dynamic>("trivia.stp_GetDecks", new { });
    }

    public async Task<IEnumerable<SlideDto>> GetSlidesByDeckAsync(int deckId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@DeckId", deckId);

        return await _readDb.QueryAsync<SlideDto, DynamicParameters>("trivia.stp_GetSlidesByDeck", parameters);
    }

    public async Task<int> CreateGameAsync(IWriteDb writeDb, int deckId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@DeckId", deckId);
        parameters.Add("@GameId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await writeDb.ExecuteAsync("trivia.stp_CreateGame", parameters);

        return parameters.Get<int>("@GameId");
    }

    public async Task<GameDto?> GetActiveGameAsync()
    {
        return await _readDb.QuerySingleOrDefaultAsync<GameDto, dynamic>("trivia.stp_GetActiveGame", new { });
    }

    public async Task<GameDto?> GetGameAsync(int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        return await _readDb.QuerySingleOrDefaultAsync<GameDto, DynamicParameters>("trivia.stp_GetGame", parameters);
    }

    public async Task<IEnumerable<GameDto>> GetRecentGamesAsync(DateTime sinceUtc)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@SinceUtc", sinceUtc);

        return await _readDb.QueryAsync<GameDto, DynamicParameters>("trivia.stp_GetRecentGames", parameters);
    }

    public async Task EndGameAsync(IWriteDb writeDb, int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        await writeDb.ExecuteAsync("trivia.stp_EndGame", parameters);
    }

    public async Task DismissGameAsync(IWriteDb writeDb, int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        await writeDb.ExecuteAsync("trivia.stp_DismissGame", parameters);
    }

    public async Task UpdateGameFlowAsync(IWriteDb writeDb, int gameId, string expectedPhase, int expectedPosition,
        string phase, int currentPosition, int? recapPosition)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId",           gameId);
        parameters.Add("@ExpectedPhase",    expectedPhase);
        parameters.Add("@ExpectedPosition", expectedPosition);
        parameters.Add("@Phase",            phase);
        parameters.Add("@CurrentPosition",  currentPosition);
        parameters.Add("@RecapPosition",    recapPosition);

        await writeDb.ExecuteAsync("trivia.stp_UpdateGameFlow", parameters);
    }

    public async Task SetShowWinnersAsync(IWriteDb writeDb, int gameId, bool showWinners)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId",      gameId);
        parameters.Add("@ShowWinners", showWinners);

        await writeDb.ExecuteAsync("trivia.stp_SetShowWinners", parameters);
    }

    public async Task SetMediaCommandAsync(IWriteDb writeDb, int gameId, string command)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId",  gameId);
        parameters.Add("@Command", command);

        await writeDb.ExecuteAsync("trivia.stp_SetMediaCommand", parameters);
    }

    public async Task SetMediaStatusAsync(IWriteDb writeDb, int gameId, int position, string status)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId",   gameId);
        parameters.Add("@Position", position);
        parameters.Add("@Status",   status);

        await writeDb.ExecuteAsync("trivia.stp_SetMediaStatus", parameters);
    }

    public async Task CreatePlayerAsync(IWriteDb writeDb, Guid playerId, string name, string avatar, Guid deviceToken)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId",    playerId);
        parameters.Add("@Name",        name);
        parameters.Add("@Avatar",      avatar);
        parameters.Add("@DeviceToken", deviceToken);

        await writeDb.ExecuteAsync("trivia.stp_CreatePlayer", parameters);
    }

    public async Task<PlayerDto?> GetPlayerAsync(Guid playerId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId", playerId);

        return await _readDb.QuerySingleOrDefaultAsync<PlayerDto, DynamicParameters>("trivia.stp_GetPlayer", parameters);
    }

    public async Task<PlayerDto?> GetPlayerByNameAsync(string name)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@Name", name);

        return await _readDb.QuerySingleOrDefaultAsync<PlayerDto, DynamicParameters>("trivia.stp_GetPlayerByName", parameters);
    }

    public async Task<IEnumerable<PlayerDto>> GetPlayersAsync()
    {
        return await _readDb.QueryAsync<PlayerDto, dynamic>("trivia.stp_GetPlayers", new { });
    }

    public async Task RemovePlayerAsync(IWriteDb writeDb, Guid playerId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId", playerId);

        await writeDb.ExecuteAsync("trivia.stp_RemovePlayer", parameters);
    }

    public async Task UpdatePlayerAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, string name, string avatar)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId",    playerId);
        parameters.Add("@DeviceToken", deviceToken);
        parameters.Add("@Name",        name);
        parameters.Add("@Avatar",      avatar);

        await writeDb.ExecuteAsync("trivia.stp_UpdatePlayer", parameters);
    }

    public async Task RotateDeviceTokenAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, string avatar)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId",    playerId);
        parameters.Add("@DeviceToken", deviceToken);
        parameters.Add("@Avatar",      avatar);

        await writeDb.ExecuteAsync("trivia.stp_RotateDeviceToken", parameters);
    }

    public async Task UpsertAnswerAsync(IWriteDb writeDb, Guid playerId, Guid deviceToken, int slideId, string value)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId",    playerId);
        parameters.Add("@DeviceToken", deviceToken);
        parameters.Add("@SlideId",     slideId);
        parameters.Add("@Value",       value);

        await writeDb.ExecuteAsync("trivia.stp_UpsertAnswer", parameters);
    }

    public async Task<IEnumerable<AnswerDto>> GetAnswersAsync(int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        return await _readDb.QueryAsync<AnswerDto, DynamicParameters>("trivia.stp_GetAnswers", parameters);
    }

    public async Task<IEnumerable<AnswerDto>> GetAnswersAsync(IWriteDb writeDb, int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        return await writeDb.QueryAsync<AnswerDto, DynamicParameters>("trivia.stp_GetAnswers", parameters);
    }

    public async Task SetAutoGradeAsync(IWriteDb writeDb, Guid playerId, int gameId, int slideId, decimal autoPoints, bool isMatched)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId",   playerId);
        parameters.Add("@GameId",     gameId);
        parameters.Add("@SlideId",    slideId);
        parameters.Add("@AutoPoints", autoPoints);
        parameters.Add("@IsMatched",  isMatched);

        await writeDb.ExecuteAsync("trivia.stp_SetAutoGrade", parameters);
    }

    public async Task SetOverrideGradeAsync(IWriteDb writeDb, Guid playerId, int gameId, int slideId, decimal? overridePoints)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@PlayerId",       playerId);
        parameters.Add("@GameId",         gameId);
        parameters.Add("@SlideId",        slideId);
        parameters.Add("@OverridePoints", overridePoints);

        await writeDb.ExecuteAsync("trivia.stp_SetOverrideGrade", parameters);
    }

    public async Task<IEnumerable<int>> GetShownSlidesAsync(int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        return await _readDb.QueryAsync<int, DynamicParameters>("trivia.stp_GetShownSlides", parameters);
    }

    public async Task LockRoundAsync(IWriteDb writeDb, int gameId, int roundNumber, int expectedPosition)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId",           gameId);
        parameters.Add("@RoundNumber",      roundNumber);
        parameters.Add("@ExpectedPosition", expectedPosition);

        await writeDb.ExecuteAsync("trivia.stp_LockRound", parameters);
    }

    public async Task<IEnumerable<RoundLockDto>> GetRoundLocksAsync(int gameId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@GameId", gameId);

        return await _readDb.QueryAsync<RoundLockDto, DynamicParameters>("trivia.stp_GetRoundLocks", parameters);
    }
}
