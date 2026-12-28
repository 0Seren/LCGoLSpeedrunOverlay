using LCGoL.Core.Timing;

namespace LCGoL.Core.Leaderboards;

/// <summary>Saves full game runs, and picks the run the current one is compared with.</summary>
public sealed class FullRunRecorder(JsonLinesStore<FullRunRecord> history, Runner runner, TimeProvider clock)
{
    private FullRunAttempt? _saved;

    public static JsonLinesStore<FullRunRecord> OpenHistory(string path, Action<Exception> onError) =>
        new(path, RunJson.Default.FullRunRecord, onError);

    /// <summary>The personal best as it was when the current run started.</summary>
    public FullRunRecord? Comparison { get; private set; }

    public FullRunRecord? PersonalBest(PlayerMode mode)
    {
        FullRunRecord? best = null;
        foreach (var run in history.Entries)
        {
            if (run is { Completed: true, IsValid: true } && run.Mode == mode && run.RunnerId == runner.Id
                && (best is null || run.TimeMilliseconds < best.TimeMilliseconds))
            {
                best = run;
            }
        }

        return best;
    }

    /// <summary>Call after every <see cref="FullRunTimer.Update"/>.</summary>
    /// <returns>True if a completed run has just beaten an earlier one.</returns>
    public bool Observe(FullRunTimer timer, FullRunEvent timerEvent)
    {
        bool improved = false;
        if (timer.LastAttempt is { } attempt && !ReferenceEquals(attempt, _saved))
        {
            _saved = attempt;
            var previousBest = PersonalBest(ModeFor(attempt.Players));
            var record = ToRecord(attempt);
            history.Add(record);
            improved = record is { Completed: true, IsValid: true }
                       && previousBest is not null && record.TimeMilliseconds < previousBest.TimeMilliseconds;
        }

        if (timerEvent == FullRunEvent.Started)
            Comparison = PersonalBest(ModeFor(timer.Players));

        return improved;
    }

    private static PlayerMode ModeFor(int players) => players > 1 ? PlayerMode.Coop : PlayerMode.Solo;

    private FullRunRecord ToRecord(FullRunAttempt attempt) => new()
    {
        Mode = ModeFor(attempt.Players),
        Category = RunCategory.AnyPercent,
        TimeMilliseconds = (long)attempt.Time.TotalMilliseconds,
        Date = clock.GetUtcNow(),
        RunnerId = runner.Id,
        RunnerName = runner.Name,
        Completed = attempt.Completed,
        IsValid = attempt.IsValid,
        Splits = [.. attempt.Splits.Select(split => new SplitRecord(split.Level, (long)split.Time.TotalMilliseconds))],
    };
}
