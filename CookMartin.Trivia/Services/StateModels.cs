using CookMartin.Trivia.Flow;
using CookMartin.Trivia.Scoring;

namespace CookMartin.Trivia.Services;

/// <summary>A slide as shown to any device; never carries the answer.</summary>
public sealed record SlideView(
    int SlideId,
    int Position,
    int RoundNumber,
    string Kind,
    string? Title,
    string? Text,
    string? PhotoUrl,
    string? VideoUrl,
    string? AudioUrl,
    string? QuestionType,
    IReadOnlyList<string>? Options,
    decimal? Points);

public sealed record RecapItem(SlideView Slide, string CorrectAnswer, int CorrectCount);

public sealed record PlayerTick(Guid PlayerId, string Name, string Avatar, bool HasAnswered);

/// <summary>The host's latest media command and the display's media status for the current slide.</summary>
public sealed record MediaState(int Seq, string? Command, string? Status);

public sealed record DisplayState(
    int? GameId,
    string Phase,
    SlideView? Slide,
    IReadOnlyList<PlayerTick> Players,
    MediaState Media,
    RecapItem? Recap,
    IReadOnlyList<ScoreboardRow>? Scoreboard,
    IReadOnlyList<ScoreboardRow>? Winners,
    bool ShowWinners,
    WinnersBoard? WinnersBoard,
    bool Ended,
    FinalResults? LastGame);

public sealed record GradingRow(
    Guid PlayerId,
    string PlayerName,
    int SlideId,
    int RoundNumber,
    string QuestionText,
    string Value,
    decimal? AutoPoints,
    bool? IsMatched,
    decimal? OverridePoints,
    decimal Points);

public sealed record HostState(
    DisplayState Display,
    string? CorrectAnswer,
    int AnsweredCount,
    bool RoundLocked,
    IReadOnlyList<GradingRow> Grading,
    FlowState Flow);

public sealed record MyAnswer(int SlideId, string Value);

/// <summary>A player's recap of one question: their answer, the points earned and how it graded.</summary>
public sealed record MyRecap(SlideView Slide, string CorrectAnswer, string? MyValue, decimal Points, string Result);

public sealed record PlayerState(
    int? GameId,
    string Phase,
    bool Valid,
    string? InvalidReason,
    SlideView? Slide,
    IReadOnlyList<SlideView> RoundQuestions,
    IReadOnlyList<MyAnswer> MyAnswers,
    bool RoundLocked,
    MyRecap? Recap,
    ScoreboardRow? Me);

/// <summary>The outcome of a join, with the player's id and device token when one was issued.</summary>
public sealed record JoinResult(string Outcome, Guid? PlayerId, Guid? DeviceToken);

public sealed record FinalResults(int GameId, string DeckTitle, IReadOnlyList<ScoreboardRow> Rows, IReadOnlyList<ScoreboardRow> Winners);

public sealed record WinnersBoard(IReadOnlyList<GameWinners> Games);

/// <summary>One game's round and game winners; <see cref="GameWinnerRows"/> are the leaders while the game has not <see cref="Ended"/>.</summary>
public sealed record GameWinners(int GameId, string DeckTitle, IReadOnlyList<RoundWinner> Rounds, IReadOnlyList<ScoreboardRow> GameWinnerRows, bool Ended);

public sealed record RoundWinner(int RoundNumber, string RoundTitle, IReadOnlyList<ScoreboardRow> Winners);
