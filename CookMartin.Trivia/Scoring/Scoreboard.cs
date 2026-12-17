namespace CookMartin.Trivia.Scoring;

public sealed record PlayerRef(Guid PlayerId, string Name, string Avatar);

public sealed record ScoredAnswer(Guid PlayerId, int RoundNumber, decimal Points);

public sealed record ScoreboardRow(Guid PlayerId, string Name, string Avatar, int Rank, decimal RoundPoints, decimal TotalPoints);

public static class Scoreboard
{
    /// <summary>Ranked rows through <paramref name="roundNumber"/>, highest total first, ties sharing a rank (1, 1, 3).</summary>
    public static IReadOnlyList<ScoreboardRow> Build(
        IReadOnlyList<PlayerRef> players, IReadOnlyList<ScoredAnswer> answers, int roundNumber)
    {
        var sorted = players
            .Select(p => (Player: p,
                Round: answers.Where(a => a.PlayerId == p.PlayerId && a.RoundNumber == roundNumber).Sum(a => a.Points),
                Total: answers.Where(a => a.PlayerId == p.PlayerId && a.RoundNumber <= roundNumber).Sum(a => a.Points)))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Player.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = new List<ScoreboardRow>(sorted.Count);
        for (var i = 0; i < sorted.Count; i++)
        {
            var x = sorted[i];
            var rank = i > 0 && x.Total == sorted[i - 1].Total ? rows[i - 1].Rank : i + 1;
            rows.Add(new ScoreboardRow(x.Player.PlayerId, x.Player.Name, x.Player.Avatar, rank, x.Round, x.Total));
        }
        return rows;
    }

    /// <summary>Rows tied for the highest round points; empty when that maximum is 0.</summary>
    public static IReadOnlyList<ScoreboardRow> RoundWinners(IReadOnlyList<ScoreboardRow> rows) =>
        TopBy(rows, r => r.RoundPoints);

    /// <summary>Rows tied for the highest total points; empty when that maximum is 0.</summary>
    public static IReadOnlyList<ScoreboardRow> GameWinners(IReadOnlyList<ScoreboardRow> rows) =>
        TopBy(rows, r => r.TotalPoints);

    private static IReadOnlyList<ScoreboardRow> TopBy(IReadOnlyList<ScoreboardRow> rows, Func<ScoreboardRow, decimal> points)
    {
        var max = rows.Count == 0 ? 0 : rows.Max(points);
        return max > 0 ? rows.Where(r => points(r) == max).ToList() : [];
    }
}
