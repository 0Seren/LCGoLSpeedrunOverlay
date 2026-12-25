namespace LCGoL.Core.Leaderboards;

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
}
