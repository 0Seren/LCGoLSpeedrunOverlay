using LCGoL.Core.Display;
using LCGoL.Core.Formatting;
using LCGoL.Core.Timing;
using LiveSplit.Model;

namespace LiveSplit.LCGoL;

/// <summary>Tells the overlay, if there is one in the game, what LiveSplit's timer shows.</summary>
internal sealed class RunPublisher(LiveSplitState state) : IDisposable
{
    private int? _gameId;
    private RunChannel? _channel;

    public void Update(int? gameId)
    {
        if (gameId != _gameId)
        {
            Close();
            _gameId = gameId;
            _channel = gameId is { } id ? new RunChannel(RunChannel.NameFor(id)) : null;
        }

        _channel?.Write(CurrentRun());
    }

    private RunView CurrentRun()
    {
        var run = state.Run;
        int completed = Math.Max(0, state.CurrentSplitIndex);
        int first = RunView.FirstShown(completed, run.Count);

        var rows = new List<RunRow>(RunView.Columns);
        for (int i = first; i < run.Count && rows.Count < RunView.Columns; i++)
        {
            rows.Add(new RunRow(
                LevelNames.ShortSplitName(run[i].Name ?? ""),
                i < completed ? run[i].SplitTime.GameTime : null,
                run[i].Comparisons[state.CurrentComparison].GameTime));
        }

        var time = state.CurrentTime.GameTime ?? TimeSpan.Zero;
        return new RunView
        {
            Status = state.CurrentPhase switch
            {
                TimerPhase.NotRunning => FullRunStatus.Idle,
                TimerPhase.Ended => FullRunStatus.Finished,
                _ => FullRunStatus.Running,
            },
            Rows = rows,
            Completed = completed - first,
            Time = time,
            CurrentSplitTime = time - LastSplitTime(run, completed),
            IsTicking = state.CurrentPhase == TimerPhase.Running && !state.IsGameTimePaused,
        };
    }

    private static TimeSpan LastSplitTime(IRun run, int completed)
    {
        for (int i = completed - 1; i >= 0; i--)
        {
            if (run[i].SplitTime.GameTime is { } time)
                return time;
        }

        return TimeSpan.Zero;
    }

    private void Close()
    {
        _channel?.WriteGone();
        _channel?.Dispose();
        _channel = null;
    }

    public void Dispose() => Close();
}
