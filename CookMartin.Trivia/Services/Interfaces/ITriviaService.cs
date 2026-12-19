using CookMartin.Data.Models.Trivia;
using CookMartin.Trivia.Decks;
using CookMartin.Trivia.Flow;

namespace CookMartin.Trivia.Services.Interfaces;

public interface ITriviaService
{
    Task<int> ImportDeckAsync(DeckDefinition deck);
    Task<IEnumerable<DeckDto>> GetDecksAsync();
    Task<int> StartGameAsync(int deckId);
    Task NextAsync(FlowState expected);
    Task PreviousAsync(FlowState expected);
    Task LockRoundAsync(FlowState expected);
    Task StartRecapAsync(FlowState expected);
    Task ShowScoreboardAsync(FlowState expected);
    Task SetShowWinnersAsync(bool show);
    Task EndGameAsync(FlowState expected);
    Task DismissGameAsync();
    Task SetMediaCommandAsync(string command);
    Task OverrideGradeAsync(Guid playerId, int slideId, decimal points);
    Task RemovePlayerAsync(Guid playerId);
    Task<HostState> GetHostStateAsync();

    Task<DisplayState> GetDisplayStateAsync();
    Task SetMediaStatusAsync(int position, string status);

    Task<JoinResult> JoinAsync(string name, string avatar, bool confirmRejoin);
    Task UpdatePlayerAsync(Guid playerId, Guid deviceToken, string name, string avatar);
    Task SaveAnswerAsync(Guid playerId, Guid deviceToken, int slideId, string value);
    Task<PlayerState> GetPlayerStateAsync(Guid playerId, Guid deviceToken);

    Task<FinalResults> GetGameResultsAsync(int gameId);
    Task<WinnersBoard> GetWinnersBoardAsync();
}
