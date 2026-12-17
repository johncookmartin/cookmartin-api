using CookMartin.Data.Models.Trivia;
using CookMartin.Trivia.Decks;

namespace CookMartin.Trivia.Services.Interfaces;

public interface ITriviaService
{
    Task<int> ImportDeckAsync(DeckDefinition deck);
    Task<IEnumerable<DeckDto>> GetDecksAsync();
    Task<int> StartGameAsync(int deckId);
    Task NextAsync();
    Task PreviousAsync();
    Task LockRoundAsync();
    Task StartRecapAsync();
    Task ShowScoreboardAsync();
    Task SetShowWinnersAsync(bool show);
    Task EndGameAsync();
    Task SetMediaCommandAsync(string command);
    Task OverrideGradeAsync(Guid playerId, int slideId, decimal points);
    Task RemovePlayerAsync(Guid playerId);
    Task<HostState> GetHostStateAsync();

    Task<DisplayState> GetDisplayStateAsync();
    Task SetMediaStatusAsync(int position, string status);

    Task<JoinResult> JoinAsync(string name, string avatar, bool confirmRejoin);
    Task SaveAnswerAsync(Guid playerId, Guid deviceToken, int slideId, string value);
    Task<PlayerState> GetPlayerStateAsync(Guid playerId, Guid deviceToken);

    Task<FinalResults> GetGameResultsAsync(int gameId);
    Task<WinnersBoard> GetWinnersBoardAsync();
}
