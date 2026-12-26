namespace LCGoL.Core.Leaderboards;

/// <param name="Position">Counted from 1.</param>
/// <param name="Submitted">False for a time that is only on this PC.</param>
public readonly record struct Standing(int Position, RunRecord Run, bool Submitted = true);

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
    /// The top of the standings in <paramref name="rows"/> rows. A runner placed below them takes the last row.
    /// </summary>
    public static IReadOnlyList<Standing> Top(IReadOnlyList<Standing> standings, int rows, string runnerId)
    {
        var top = standings.Take(rows).ToList();
        foreach (var standing in standings.Skip(rows))
        {
            if (standing.Run.RunnerId == runnerId)
                top[^1] = standing;
        }

        return top;
    }
}
