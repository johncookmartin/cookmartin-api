using CookMartin.API.Hubs;
using CookMartin.API.Models.Trivia;
using CookMartin.Trivia.Decks;
using CookMartin.Trivia.Flow;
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
        var logger = app.Logger;

        var group = app.MapGroup("/trivia")
            .AllowAnonymous()
            .WithTags("Trivia");

        var hostGroup = app.MapGroup("/trivia/host")
            .RequireAuthorization()
            .WithTags("Trivia");

        group.MapGet("display/state", (ITriviaService trivia) =>
            Read(() => trivia.GetDisplayStateAsync(), logger))
            .WithName("GetTriviaDisplayState");

        group.MapPost("display/media-status", (MediaStatusRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SetMediaStatusAsync(request.Position, request.Status), hub, AnswersChanged, logger))
            .WithName("SetTriviaMediaStatus");

        group.MapPost("players", (JoinRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Read(async () =>
            {
                var result = await trivia.JoinAsync(request.Name, request.Avatar, request.ConfirmRejoin);
                if (result.PlayerId is not null)
                    await hub.Clients.All.SendAsync(GameChanged);
                return result;
            }, logger))
            .WithName("JoinTrivia");

        group.MapPut("players/{playerId:guid}", (Guid playerId, [FromHeader(Name = "X-Device-Token")] Guid deviceToken, UpdatePlayerRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.UpdatePlayerAsync(playerId, deviceToken, request.Name, request.Avatar), hub, GameChanged, logger))
            .WithName("UpdateTriviaPlayer");

        group.MapGet("players/{playerId:guid}/state", (Guid playerId, [FromHeader(Name = "X-Device-Token")] Guid deviceToken, ITriviaService trivia) =>
            Read(() => trivia.GetPlayerStateAsync(playerId, deviceToken), logger))
            .WithName("GetTriviaPlayerState");

        group.MapPut("answers", (SaveAnswerRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SaveAnswerAsync(request.PlayerId, request.DeviceToken, request.SlideId, request.Value), hub, AnswersChanged, logger))
            .WithName("SaveTriviaAnswer");

        group.MapGet("games/{gameId:int}/results", (int gameId, ITriviaService trivia) =>
            Read(() => trivia.GetGameResultsAsync(gameId), logger))
            .WithName("GetTriviaGameResults");

        group.MapGet("winners", (ITriviaService trivia) =>
            Read(() => trivia.GetWinnersBoardAsync(), logger))
            .WithName("GetTriviaWinners");

        hostGroup.MapGet("state", (ITriviaService trivia) =>
            Read(() => trivia.GetHostStateAsync(), logger))
            .WithName("GetTriviaHostState");

        hostGroup.MapGet("decks", (ITriviaService trivia) =>
            Read(() => trivia.GetDecksAsync(), logger))
            .WithName("GetTriviaDecks");

        hostGroup.MapPost("decks", (DeckDefinition deck, ITriviaService trivia) =>
            Read(async () => new { deckId = await trivia.ImportDeckAsync(deck) }, logger))
            .WithName("ImportTriviaDeck");

        hostGroup.MapPost("games", (StartGameRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Read(async () =>
            {
                var gameId = await trivia.StartGameAsync(request.DeckId);
                await hub.Clients.All.SendAsync(GameChanged);
                return new { gameId };
            }, logger))
            .WithName("StartTriviaGame");

        hostGroup.MapPost("next", (HostFlowRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.NextAsync(Expected(request)), hub, GameChanged, logger)).WithName("TriviaNext");

        hostGroup.MapPost("previous", (HostFlowRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.PreviousAsync(Expected(request)), hub, GameChanged, logger)).WithName("TriviaPrevious");

        hostGroup.MapPost("lock-round", (HostFlowRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.LockRoundAsync(Expected(request)), hub, GameChanged, logger)).WithName("TriviaLockRound");

        hostGroup.MapPost("recap", (HostFlowRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.StartRecapAsync(Expected(request)), hub, GameChanged, logger)).WithName("TriviaRecap");

        hostGroup.MapPost("scoreboard", (HostFlowRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.ShowScoreboardAsync(Expected(request)), hub, GameChanged, logger)).WithName("TriviaScoreboard");

        hostGroup.MapPost("end", (HostFlowRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.EndGameAsync(Expected(request)), hub, GameChanged, logger)).WithName("TriviaEnd");

        hostGroup.MapPost("dismiss", (ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.DismissGameAsync(), hub, GameChanged, logger)).WithName("TriviaDismiss");

        hostGroup.MapPost("winners", (ShowWinnersRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SetShowWinnersAsync(request.Show), hub, GameChanged, logger))
            .WithName("TriviaShowWinners");

        hostGroup.MapPost("media", (MediaCommandRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.SetMediaCommandAsync(request.Command), hub, GameChanged, logger))
            .WithName("TriviaMediaCommand");

        hostGroup.MapPut("grades/{playerId:guid}/{slideId:int}", (Guid playerId, int slideId, OverrideGradeRequest request, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.OverrideGradeAsync(playerId, slideId, request.Points), hub, GameChanged, logger))
            .WithName("TriviaOverrideGrade");

        hostGroup.MapDelete("players/{playerId:guid}", (Guid playerId, ITriviaService trivia, IHubContext<TriviaHub> hub) =>
            Mutate(() => trivia.RemovePlayerAsync(playerId), hub, GameChanged, logger))
            .WithName("TriviaRemovePlayer");
    }

    private static FlowState Expected(HostFlowRequest request) =>
        new(request.Phase, request.CurrentPosition, request.RecapPosition);

    private static async Task<IResult> Read<T>(Func<Task<T>> read, ILogger logger)
    {
        try
        {
            return Results.Ok(new { ok = true, data = await read() });
        }
        catch (Exception ex)
        {
            return Fail(ex, logger);
        }
    }

    private static async Task<IResult> Mutate(Func<Task> action, IHubContext<TriviaHub> hub, string hubEvent, ILogger logger)
    {
        try
        {
            await action();
            await hub.Clients.All.SendAsync(hubEvent);
            return Results.Ok(new { ok = true });
        }
        catch (Exception ex)
        {
            return Fail(ex, logger);
        }
    }

    private static IResult Fail(Exception ex, ILogger logger) => ex switch
    {
        DeckValidationException deck => Results.BadRequest(new { ok = false, error = "Invalid deck", errors = deck.Errors }),
        SqlException { Number: >= 50001 and <= 50099 } => Results.Conflict(new { ok = false, error = ex.Message }),
        SqlException { Number: 2601 or 2627 } => Results.Conflict(new { ok = false, error = "Already exists, try again" }),
        InvalidOperationException => Results.Conflict(new { ok = false, error = ex.Message }),
        ArgumentException => Results.BadRequest(new { ok = false, error = ex.Message }),
        _ => ServerError(ex, logger)
    };

    private static IResult ServerError(Exception ex, ILogger logger)
    {
        logger.LogError(ex, "Trivia request failed");
        return Results.Json(new { ok = false, error = "Server error, try again" }, statusCode: StatusCodes.Status500InternalServerError);
    }
}
