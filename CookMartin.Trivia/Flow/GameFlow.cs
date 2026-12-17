namespace CookMartin.Trivia.Flow;

public static class GamePhase
{
    public const string Lobby = "Lobby", Slides = "Slides", Recap = "Recap", Scoreboard = "Scoreboard", Final = "Final";
}

public sealed record SlideRef(int Position, int RoundNumber, bool IsQuestion);

public sealed record FlowState(string Phase, int CurrentPosition, int? RecapPosition);

public static class GameFlow
{
    public static FlowState Start() => new(GamePhase.Lobby, 0, null);

    /// <summary>Round number of the current slide, or 0 in the lobby.</summary>
    public static int CurrentRound(FlowState s, IReadOnlyList<SlideRef> slides) =>
        slides.FirstOrDefault(x => x.Position == s.CurrentPosition)?.RoundNumber ?? 0;

    public static FlowState Next(FlowState s, IReadOnlyList<SlideRef> slides, IReadOnlySet<int> lockedRounds, IReadOnlySet<int> shownPositions)
    {
        var round = CurrentRound(s, slides);
        switch (s.Phase)
        {
            case GamePhase.Lobby:
                return s with { Phase = GamePhase.Slides, CurrentPosition = slides.Min(x => x.Position) };
            case GamePhase.Slides:
                if (lockedRounds.Contains(round)) throw new InvalidOperationException("Start the recap");
                var next = slides.FirstOrDefault(x => x.Position > s.CurrentPosition && x.RoundNumber == round);
                if (next is null) throw new InvalidOperationException("Lock the round first");
                return s with { CurrentPosition = next.Position };
            case GamePhase.Recap:
                var nextShown = ShownQuestions(round, slides, shownPositions).FirstOrDefault(p => p > s.RecapPosition);
                return nextShown == 0 ? ShowScoreboard(s) : s with { RecapPosition = nextShown };
            case GamePhase.Scoreboard:
                var first = slides.Where(x => x.RoundNumber > round).OrderBy(x => x.Position).FirstOrDefault();
                return first is null
                    ? End(s)
                    : new FlowState(GamePhase.Slides, first.Position, null);
            default:
                throw new InvalidOperationException("The game is over");
        }
    }

    public static FlowState Previous(FlowState s, IReadOnlyList<SlideRef> slides, IReadOnlySet<int> lockedRounds, IReadOnlySet<int> shownPositions)
    {
        var round = CurrentRound(s, slides);
        switch (s.Phase)
        {
            case GamePhase.Slides:
                var prev = slides.LastOrDefault(x => x.Position < s.CurrentPosition && x.RoundNumber == round);
                return prev is null ? s : s with { CurrentPosition = prev.Position };
            case GamePhase.Recap:
                var prior = ShownQuestions(round, slides, shownPositions).LastOrDefault(p => p < s.RecapPosition);
                return prior == 0 ? s : s with { RecapPosition = prior };
            default:
                return s;
        }
    }

    public static FlowState StartRecap(FlowState s, IReadOnlyList<SlideRef> slides, IReadOnlySet<int> lockedRounds, IReadOnlySet<int> shownPositions)
    {
        if (s.Phase != GamePhase.Slides) throw new InvalidOperationException("Recap is only available during a round");
        var round = CurrentRound(s, slides);
        if (!lockedRounds.Contains(round)) throw new InvalidOperationException("Lock the round first");
        var first = ShownQuestions(round, slides, shownPositions).FirstOrDefault();
        return first == 0 ? s with { Phase = GamePhase.Scoreboard, RecapPosition = null } : s with { Phase = GamePhase.Recap, RecapPosition = first };
    }

    /// <summary>Moves to the scoreboard from a recap, or from a locked round's slides when <paramref name="slides"/> and <paramref name="lockedRounds"/> are given.</summary>
    public static FlowState ShowScoreboard(FlowState s, IReadOnlyList<SlideRef>? slides = null, IReadOnlySet<int>? lockedRounds = null)
    {
        var fromLockedSlides = s.Phase == GamePhase.Slides && slides is not null && lockedRounds is not null
            && lockedRounds.Contains(CurrentRound(s, slides));
        if (s.Phase != GamePhase.Recap && !fromLockedSlides) throw new InvalidOperationException("Lock the round first");
        return s with { Phase = GamePhase.Scoreboard, RecapPosition = null };
    }

    public static FlowState End(FlowState s) => s with { Phase = GamePhase.Final, RecapPosition = null };

    private static IEnumerable<int> ShownQuestions(int round, IReadOnlyList<SlideRef> slides, IReadOnlySet<int> shown) =>
        slides.Where(x => x.RoundNumber == round && x.IsQuestion && shown.Contains(x.Position))
            .Select(x => x.Position).OrderBy(p => p);
}
