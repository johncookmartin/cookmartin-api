using CookMartin.API.Hubs;
using CookMartin.API.Models.Trivia;
using CookMartin.Trivia.Decks;
using CookMartin.Trivia.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;

namespace CookMartin.API.Endpoints.Trivia;

public static class TriviaEndpoints
{
    private const string GameChanged = "GameChanged";
    private const string AnswersChanged = "AnswersChanged";

    public static void MapTriviaEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/trivia")
            .AllowAnonymous()
            .WithTags("Trivia");

        var hostGroup = app.MapGroup("/trivia/host")
            .RequireAuthorization()
            .WithTags("Trivia");

        group.MapGet("display/state", (ITriviaService trivia) =>
            Read(() => trivia.GetDisplayStateAsync()))
            .WithName("GetTriviaDisplayState");

        group.MapPost("display/media-status", (MediaStatusRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SetMediaStatusAsync(request.Position, request.Status), hub, AnswersChanged))
            .WithName("SetTriviaMediaStatus");

        group.MapPost("players", async (JoinRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
        {
            try
            {
                var result = await trivia.JoinAsync(request.Name, request.Avatar, request.ConfirmRejoin);
                if (result.PlayerId is not null)
                    await hub.Clients.All.SendAsync(GameChanged);
                return Results.Ok(new { ok = true, data = result });
            }
            catch (Exception ex)
            {
                return Fail(ex);
            }
        })
        .WithName("JoinTrivia");

        group.MapGet("players/{playerId:guid}/state", (Guid playerId, [FromQuery] Guid deviceToken, ITriviaService trivia) =>
            Read(() => trivia.GetPlayerStateAsync(playerId, deviceToken)))
            .WithName("GetTriviaPlayerState");

        group.MapPut("answers", (SaveAnswerRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SaveAnswerAsync(request.PlayerId, request.DeviceToken, request.SlideId, request.Value), hub, AnswersChanged))
            .WithName("SaveTriviaAnswer");

        group.MapGet("games/{gameId:int}/results", (int gameId, ITriviaService trivia) =>
            Read(() => trivia.GetGameResultsAsync(gameId)))
            .WithName("GetTriviaGameResults");

        group.MapGet("winners", (ITriviaService trivia) =>
            Read(() => trivia.GetWinnersBoardAsync()))
            .WithName("GetTriviaWinners");

        hostGroup.MapGet("state", (ITriviaService trivia) =>
            Read(() => trivia.GetHostStateAsync()))
            .WithName("GetTriviaHostState");

        hostGroup.MapGet("decks", (ITriviaService trivia) =>
            Read(() => trivia.GetDecksAsync()))
            .WithName("GetTriviaDecks");

        hostGroup.MapPost("decks", async (DeckDefinition deck, ITriviaService trivia) =>
        {
            try
            {
                var deckId = await trivia.ImportDeckAsync(deck);
                return Results.Ok(new { ok = true, data = new { deckId } });
            }
            catch (Exception ex)
            {
                return Fail(ex);
            }
        })
        .WithName("ImportTriviaDeck");

        hostGroup.MapPost("games", async (StartGameRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
        {
            try
            {
                var gameId = await trivia.StartGameAsync(request.DeckId);
                await hub.Clients.All.SendAsync(GameChanged);
                return Results.Ok(new { ok = true, data = new { gameId } });
            }
            catch (Exception ex)
            {
                return Fail(ex);
            }
        })
        .WithName("StartTriviaGame");

        hostGroup.MapPost("next", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(trivia.NextAsync, hub, GameChanged)).WithName("TriviaNext");

        hostGroup.MapPost("previous", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(trivia.PreviousAsync, hub, GameChanged)).WithName("TriviaPrevious");

        hostGroup.MapPost("lock-round", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(trivia.LockRoundAsync, hub, GameChanged)).WithName("TriviaLockRound");

        hostGroup.MapPost("recap", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(trivia.StartRecapAsync, hub, GameChanged)).WithName("TriviaRecap");

        hostGroup.MapPost("scoreboard", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(trivia.ShowScoreboardAsync, hub, GameChanged)).WithName("TriviaScoreboard");

        hostGroup.MapPost("end", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(trivia.EndGameAsync, hub, GameChanged)).WithName("TriviaEnd");

        hostGroup.MapPost("winners", (ShowWinnersRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SetShowWinnersAsync(request.Show), hub, GameChanged))
            .WithName("TriviaShowWinners");

        hostGroup.MapPost("media", (MediaCommandRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SetMediaCommandAsync(request.Command), hub, GameChanged))
            .WithName("TriviaMediaCommand");

        hostGroup.MapPut("grades/{playerId:guid}/{slideId:int}", (Guid playerId, int slideId, OverrideGradeRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.OverrideGradeAsync(playerId, slideId, request.Points), hub, GameChanged))
            .WithName("TriviaOverrideGrade");

        hostGroup.MapDelete("players/{playerId:guid}", (Guid playerId, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.RemovePlayerAsync(playerId), hub, GameChanged))
            .WithName("TriviaRemovePlayer");
    }

    private static async Task<IResult> Read<T>(Func<Task<T>> read)
    {
        try
        {
            return Results.Ok(new { ok = true, data = await read() });
        }
        catch (Exception ex)
        {
            return Fail(ex);
        }
    }

    private static async Task<IResult> Mutate(Func<Task> action, IHubContext<TriviaHub> hub, string hubEvent)
    {
        try
        {
            await action();
            await hub.Clients.All.SendAsync(hubEvent);
            return Results.Ok(new { ok = true });
        }
        catch (Exception ex)
        {
            return Fail(ex);
        }
    }

    private static IResult Fail(Exception ex) => ex switch
    {
        DeckValidationException deck => Results.BadRequest(new { ok = false, error = "Invalid deck", errors = deck.Errors }),
        SqlException { Number: >= 50001 and <= 50099 } => Results.Conflict(new { ok = false, error = ex.Message }),
        SqlException { Number: 2601 or 2627 } => Results.Conflict(new { ok = false, error = "Already exists, try again" }),
        InvalidOperationException => Results.Conflict(new { ok = false, error = ex.Message }),
        _ => Results.BadRequest(new { ok = false, error = ex.Message })
    };
}
