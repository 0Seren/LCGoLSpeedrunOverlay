using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Display;

/// <summary>
/// Shows the overlay's own run, compared with the personal best. Before a run it lists the levels and the
/// times to beat.
/// </summary>
public sealed class FullRunView(FullRunTimer timer, FullRunRecorder runs)
{
    private const int LevelCount = (int)GameLevel.XolotlsStronghold + 1;

    /// <param name="players">How many are playing, which decides the personal best shown before a run.</param>
    public RunView Current(int players)
    {
        // The timer still holds the last run's values between runs.
        bool waiting = timer.Status == FullRunStatus.Idle;
        var best = waiting
            ? runs.PersonalBest(players > 1 ? PlayerMode.Coop : PlayerMode.Solo)
            : runs.Comparison;

        int completed = waiting ? 0 : timer.Splits.Count;
        int first = RunView.FirstShown(completed, LevelCount);
        return new RunView
        {
            Status = timer.Status,
            Rows = Rows(best, first, completed),
            Completed = completed - first,
            Time = waiting ? TimeSpan.Zero : timer.Time,
            CurrentSplitTime = waiting ? TimeSpan.Zero : timer.CurrentSplitTime,
            IsValid = waiting || timer.IsValid,
        };
    }

    private List<RunRow> Rows(FullRunRecord? best, int first, int completed)
    {
        var rows = new List<RunRow>(RunView.Columns);
        var upcoming = GameLevel.TempleOfLight;
        for (int column = 0; column < first + RunView.Columns; column++)
        {
            GameLevel level;
            TimeSpan? time = null;
            if (column < completed)
            {
                level = timer.Splits[column].Level;
                time = timer.Splits[column].Time;
            }
            else
            {
                // The levels without a split, in the order the game plays them.
                while (completed > 0 && timer.HasSplit(upcoming))
                    upcoming++;
                level = upcoming++;
            }

            if (column >= first)
                rows.Add(new RunRow(level.ShortName(), time, best?.SplitTime(level)));
        }

        return rows;
    }
}
