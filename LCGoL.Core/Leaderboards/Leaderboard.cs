namespace LCGoL.Core.Leaderboards;

/// <param name="Position">Counted from 1.</param>
/// <param name="Submitted">False for a time that is only on this PC.</param>
public readonly record struct Standing(int Position, RunRecord Run, bool Submitted = true);

/// <summary>One line of a board as shown.</summary>
/// <param name="Position">Null for the latest run when it did not improve on the runner's best.</param>
public readonly record struct BoardRow(int? Position, RunRecord Run, bool Submitted = true);

/// <summary>Rules for comparing runs, whichever source they came from.</summary>
public static class Leaderboard
{
    /// <summary>The fastest valid run on a board by one runner, or null if there is none.</summary>
    public static RunRecord? PersonalBest(IReadOnlyList<RunRecord> entries, Board board, string runnerId)
    {
        RunRecord? best = null;
        for (int i = 0; i < entries.Count; i++)
        {
            var run = entries[i];
            if (run.IsValid && run.Board == board && run.RunnerId == runnerId
                && (best is null || run.TimeMilliseconds < best.TimeMilliseconds))
            {
                best = run;
            }
        }

        return best;
    }

    /// <summary>Each runner's fastest valid run on a board, fastest first. A tie goes to the earlier run.</summary>
    public static IReadOnlyList<Standing> Standings(IReadOnlyList<RunRecord> entries, Board board) =>
    [
        .. entries
            .Where(run => run.IsValid && run.Board == board)
            .OrderBy(run => run.TimeMilliseconds)
            .ThenBy(run => run.Date)
            .DistinctBy(run => run.RunnerId)
            .Select((run, index) => new Standing(index + 1, run)),
    ];

    /// <summary>
    /// The top of the standings in <paramref name="count"/> rows. A runner placed below them takes the last row.
    /// If <paramref name="latest"/> is slower than that runner's best, it gets one more row, placed by its time.
    /// </summary>
    public static IReadOnlyList<BoardRow> Rows(
        IReadOnlyList<Standing> standings, int count, string runnerId, RunRecord? latest = null)
    {
        static BoardRow Row(Standing standing) => new(standing.Position, standing.Run, standing.Submitted);

        var rows = standings.Take(count).Select(Row).ToList();
        var own = standings.FirstOrDefault(standing => standing.Run.RunnerId == runnerId);
        if (own.Run is null)
            return rows;

        if (own.Position > count)
            rows[^1] = Row(own);

        if (latest is { IsValid: true } && latest.TimeMilliseconds > own.Run.TimeMilliseconds)
        {
            int after = rows.FindLastIndex(row => row.Run.TimeMilliseconds <= latest.TimeMilliseconds);
            rows.Insert(after + 1, new BoardRow(null, latest));
        }

        return rows;
    }
}
