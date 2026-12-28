using LCGoL.Core.Game;

namespace LCGoL.Core.Timing;

public enum FullRunStatus
{
    Idle,
    Running,
    Finished,
}

/// <param name="Level">The level that was completed.</param>
/// <param name="Time">Load removed time from the start of the run.</param>
public readonly record struct Split(GameLevel Level, TimeSpan Time);

/// <summary>A run that has ended, whether it was completed or given up.</summary>
public sealed record FullRunAttempt(IReadOnlyList<Split> Splits, TimeSpan Time, int Players, bool Completed, bool IsValid);

public enum FullRunEvent
{
    None,
    Started,
    Split,
    Finished,
    Reset,
}

/// <summary>Times a full game run from the <see cref="RunSignals"/>.</summary>
public sealed class FullRunTimer(TimeProvider clock)
{
    private const GameLevel LastLevel = GameLevel.XolotlsStronghold;

    private readonly LoadRemovedStopwatch _stopwatch = new(clock);
    private readonly List<Split> _splits = [];
    private bool _loading;

    public FullRunStatus Status { get; private set; }

    public IReadOnlyList<Split> Splits => _splits;

    public TimeSpan Time => _stopwatch.Elapsed;

    /// <summary>
    /// Load removed time since the last split. Unlike the level's IL time, this includes whatever comes
    /// between the previous Level Complete screen and the level starting.
    /// </summary>
    public TimeSpan CurrentSplitTime => _splits.Count == 0 ? Time : Time - _splits[^1].Time;

    /// <summary>Whether this level already has its split, as it does until the next level loads.</summary>
    public bool HasSplit(GameLevel level) => _splits.Exists(split => split.Level == level);

    public int Players { get; private set; }

    /// <summary>False once the run has broken the speedrun rules.</summary>
    public bool IsValid { get; private set; } = true;

    /// <summary>The last run that ended with at least one split.</summary>
    public FullRunAttempt? LastAttempt { get; private set; }

    public FullRunEvent Update(RunSignals signals, in GameSnapshot game)
    {
        if (signals.HasFlag(RunSignals.LoadStarted))
            _loading = true;
        if (signals.HasFlag(RunSignals.LoadFinished))
            _loading = false;

        var result = FullRunEvent.None;
        if (signals.HasFlag(RunSignals.Reset) && Status != FullRunStatus.Idle)
        {
            Abandon();
            result = FullRunEvent.Reset;
        }

        if (signals.HasFlag(RunSignals.Start))
        {
            Start(game);
            return FullRunEvent.Started;
        }

        if (Status != FullRunStatus.Running)
            return result;

        IsValid &= game.HasValidDisplaySettings;
        if (_loading)
            _stopwatch.Pause();
        else
            _stopwatch.Resume();

        // A level replayed from its end screen is not split a second time.
        var level = game.Level;
        if (!signals.HasFlag(RunSignals.Split) || HasSplit(level))
            return result;

        _splits.Add(new Split(level, Time));
        if (level != LastLevel)
            return FullRunEvent.Split;

        _stopwatch.Pause();
        Status = FullRunStatus.Finished;
        LastAttempt = Attempt(completed: true);
        return FullRunEvent.Finished;
    }

    /// <summary>Marks the run under way as not counting, for a reason the game does not show.</summary>
    public void Invalidate()
    {
        if (Status == FullRunStatus.Running)
            IsValid = false;
    }

    private void Start(in GameSnapshot game)
    {
        if (Status == FullRunStatus.Running)
            Abandon();

        Status = FullRunStatus.Running;
        Players = game.PlayerCount;
        IsValid = game.HasValidDisplaySettings;
        _splits.Clear();
        _stopwatch.Restart();
        if (_loading)
            _stopwatch.Pause();
    }

    private void Abandon()
    {
        _stopwatch.Pause();
        if (Status == FullRunStatus.Running && _splits.Count > 0)
            LastAttempt = Attempt(completed: false);

        Status = FullRunStatus.Idle;
        _splits.Clear();
    }

    private FullRunAttempt Attempt(bool completed) => new([.. _splits], Time, Players, completed, IsValid);
}
