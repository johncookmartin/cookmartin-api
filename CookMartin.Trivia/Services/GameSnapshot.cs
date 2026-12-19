using System.Text.Json;
using CookMartin.Data.Models.Trivia;
using CookMartin.Data.SqlAccess.Trivia.Interfaces;
using CookMartin.Trivia.Decks;
using CookMartin.Trivia.Flow;
using CookMartin.Trivia.Grading;
using CookMartin.Trivia.Scoring;

namespace CookMartin.Trivia.Services;

/// <summary>One game's persisted state, read once, with the role views built from it.</summary>
internal sealed class GameSnapshot
{
    public const string RoundTitleKind = "roundTitle";

    public static readonly DisplayState EmptyDisplay =
        new(null, GamePhase.Lobby, null, [], new MediaState(0, null, null), null, null, null, false, null, false, null);

    public GameDto Game { get; }
    public IReadOnlyList<SlideDto> Slides { get; }
    public IReadOnlyList<SlideRef> SlideRefs { get; }
    public IReadOnlySet<int> Shown { get; }
    public IReadOnlySet<int> Locked { get; }
    public IReadOnlyList<PlayerDto> Players { get; }
    /// <summary>Answers with a non-blank value; a cleared answer counts as no answer.</summary>
    public IReadOnlyList<AnswerDto> Answers { get; }

    private readonly Dictionary<int, SlideDto> _slideById;

    private GameSnapshot(GameDto game, IEnumerable<SlideDto> slides, IEnumerable<int> shown, IEnumerable<RoundLockDto> locks,
        IEnumerable<PlayerDto> players, IEnumerable<AnswerDto> answers)
    {
        Game = game;
        Slides = slides.OrderBy(s => s.Position).ToList();
        SlideRefs = Slides.Select(s => new SlideRef(s.Position, s.RoundNumber, s.Kind == DeckValidator.QuestionKind)).ToList();
        Shown = shown.ToHashSet();
        Locked = locks.Select(l => l.RoundNumber).ToHashSet();
        Players = players.ToList();
        Answers = answers.Where(a => !string.IsNullOrWhiteSpace(a.Value)).ToList();
        _slideById = Slides.ToDictionary(s => s.SlideId);
    }

    public static async Task<GameSnapshot> LoadAsync(ITriviaRepository repo, GameDto game)
    {
        var slides = repo.GetSlidesByDeckAsync(game.DeckId);
        var shown = repo.GetShownSlidesAsync(game.GameId);
        var locks = repo.GetRoundLocksAsync(game.GameId);
        var players = repo.GetPlayersAsync();
        var answers = repo.GetAnswersAsync(game.GameId);
        await Task.WhenAll(slides, shown, locks, players, answers);
        return new(game, slides.Result, shown.Result, locks.Result, players.Result, answers.Result);
    }

    public FlowState Flow => new(Game.Phase, Game.CurrentPosition, Game.RecapPosition);
    public int CurrentRound => GameFlow.CurrentRound(Flow, SlideRefs);
    public bool RoundLocked => Locked.Contains(CurrentRound);
    public SlideDto? SlideById(int slideId) => _slideById.GetValueOrDefault(slideId);

    /// <summary>Question slides the display has shown, in deck order.</summary>
    public IEnumerable<SlideDto> ShownQuestions => Slides.Where(s => s.Kind == DeckValidator.QuestionKind && Shown.Contains(s.Position));

    public static QuestionType? TypeOf(SlideDto s) => s.QuestionType is { } type ? DeckValidator.ParseType(type) : null;

    /// <summary>The slide on screen: the recap slide in Recap, the current slide in Slides, otherwise null.</summary>
    public SlideDto? ActiveSlide => Game.Phase switch
    {
        GamePhase.Slides => SlideAt(Game.CurrentPosition),
        GamePhase.Recap => Game.RecapPosition is { } p ? SlideAt(p) : null,
        _ => null,
    };

    public static SlideView ToView(SlideDto s) => new(
        s.SlideId, s.Position, s.RoundNumber, s.Kind, s.Title, s.Text, s.PhotoUrl, s.VideoUrl, s.AudioUrl, s.QuestionType,
        s.OptionsJson is null ? null : JsonSerializer.Deserialize<List<string>>(s.OptionsJson), s.Points);

    public static QuestionKey ToQuestionKey(SlideDto s) => new(
        DeckValidator.ParseType(s.QuestionType ?? ""),
        s.Answer ?? "",
        s.AcceptJson is null ? [] : JsonSerializer.Deserialize<List<string>>(s.AcceptJson) ?? [],
        s.Points ?? 1);

    public DisplayState Display(WinnersBoard? winnersBoard)
    {
        var active = ActiveSlide;
        var answeredIds = Game.Phase == GamePhase.Slides && active?.Kind == DeckValidator.QuestionKind
            ? AnswersFor(active.SlideId).Select(a => a.PlayerId).ToHashSet()
            : [];
        var board = PhaseBoard();
        return new DisplayState(
            Game.GameId,
            Game.Phase,
            Game.Phase == GamePhase.Slides && active is not null ? ToView(active) : null,
            Players.Select(p => new PlayerTick(p.PlayerId, p.Name, p.Avatar, answeredIds.Contains(p.PlayerId))).ToList(),
            new MediaState(Game.MediaCommandSeq, Game.MediaCommand,
                Game.MediaStatusPosition == Game.CurrentPosition ? Game.MediaStatus : null),
            Game.Phase == GamePhase.Recap && active is not null
                ? new RecapItem(ToView(active), active.Answer ?? "", AnswersFor(active.SlideId).Count(a => Result(active, a) == "right"))
                : null,
            board,
            board is null ? null : Game.Phase == GamePhase.Final ? Scoreboard.GameWinners(board) : Scoreboard.RoundWinners(board),
            Game.ShowWinners,
            winnersBoard,
            !Game.IsActive,
            null);
    }

    public HostState Host(WinnersBoard? winnersBoard)
    {
        var active = ActiveSlide;
        var question = active?.Kind == DeckValidator.QuestionKind ? active : null;
        var grading = Answers
            .Select(a => (Answer: a, Slide: _slideById[a.SlideId]))
            .Where(x => Locked.Contains(x.Slide.RoundNumber) && TypeOf(x.Slide) == QuestionType.FreeText)
            .OrderBy(x => x.Slide.Position)
            .ThenBy(x => PlayerName(x.Answer.PlayerId), StringComparer.OrdinalIgnoreCase)
            .Select(x => new GradingRow(x.Answer.PlayerId, PlayerName(x.Answer.PlayerId), x.Slide.SlideId, x.Slide.RoundNumber,
                x.Slide.Text ?? "", x.Answer.Value, x.Answer.AutoPoints, x.Answer.IsMatched, x.Answer.OverridePoints, x.Slide.Points ?? 1))
            .ToList();
        return new HostState(
            Display(winnersBoard),
            RoundLocked ? question?.Answer : null,
            Game.Phase == GamePhase.Slides && question is not null ? AnswersFor(question.SlideId).Count() : 0,
            RoundLocked,
            grading,
            Flow);
    }

    public PlayerState Player(Guid playerId)
    {
        var active = ActiveSlide;
        var round = CurrentRound;
        var mine = Answers.Where(a => a.PlayerId == playerId).ToDictionary(a => a.SlideId);
        var roundQuestions = ShownQuestions.Where(s => s.RoundNumber == round).ToList();
        MyRecap? recap = null;
        if (Game.Phase == GamePhase.Recap && active is not null)
        {
            var answer = mine.GetValueOrDefault(active.SlideId);
            recap = new MyRecap(ToView(active), active.Answer ?? "", answer?.Value, answer is null ? 0 : Points(answer), Result(active, answer));
        }
        return new PlayerState(
            Game.GameId,
            Game.Phase,
            true,
            null,
            Game.Phase == GamePhase.Slides && active is not null ? ToView(active) : null,
            roundQuestions.Select(ToView).ToList(),
            roundQuestions.Where(s => mine.ContainsKey(s.SlideId)).Select(s => new MyAnswer(s.SlideId, mine[s.SlideId].Value)).ToList(),
            RoundLocked,
            recap,
            PhaseBoard()?.FirstOrDefault(r => r.PlayerId == playerId));
    }

    /// <summary>Ranked rows through the last round of the deck; only locked rounds score.</summary>
    public IReadOnlyList<ScoreboardRow> FinalBoard() => Board(Slides.Max(s => s.RoundNumber));

    public GameWinners Winners(string deckTitle) => new(
        Game.GameId,
        deckTitle,
        Locked.Order()
            .Select(r => new RoundWinner(r, RoundTitle(r), Scoreboard.RoundWinners(Board(r))))
            .ToList(),
        Scoreboard.GameWinners(FinalBoard()),
        !Game.IsActive);

    private IReadOnlyList<ScoreboardRow>? PhaseBoard() => Game.Phase switch
    {
        GamePhase.Scoreboard => Board(CurrentRound),
        GamePhase.Final => FinalBoard(),
        _ => null,
    };

    private IReadOnlyList<ScoreboardRow> Board(int roundNumber) => Scoreboard.Build(
        Players.Select(p => new PlayerRef(p.PlayerId, p.Name, p.Avatar)).ToList(),
        Answers
            .Select(a => (Answer: a, Round: _slideById[a.SlideId].RoundNumber))
            .Where(x => Locked.Contains(x.Round))
            .Select(x => new ScoredAnswer(x.Answer.PlayerId, x.Round, Points(x.Answer)))
            .ToList(),
        roundNumber);

    private static decimal Points(AnswerDto a) => a.OverridePoints ?? a.AutoPoints ?? 0;

    private static string Result(SlideDto slide, AnswerDto? answer)
    {
        if (answer is null) return "none";
        var points = Points(answer);
        if (points >= (slide.Points ?? 1)) return "right";
        return points > 0 ? "partial" : "wrong";
    }

    private SlideDto? SlideAt(int position) => Slides.FirstOrDefault(s => s.Position == position);

    private IEnumerable<AnswerDto> AnswersFor(int slideId) => Answers.Where(a => a.SlideId == slideId);

    private string PlayerName(Guid playerId) => Players.FirstOrDefault(p => p.PlayerId == playerId)?.Name ?? "";

    private string RoundTitle(int round) =>
        Slides.First(s => s.RoundNumber == round && s.Kind == RoundTitleKind).Title ?? "";
}
