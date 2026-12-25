using LCGoL.Core.Game;

namespace LCGoL.Core.Timing;

public enum LevelTimerStatus
{
    Idle,
    Running,
    Finished,
}

public enum LevelTimerEvent
{
    None,
    Started,
    Finished,
    Cancelled,
}

/// <summary>
/// Load removed time for one level: from the level finishing loading to the Level Complete screen,
/// not counting any loads in between. The first level instead starts when the game's timer does, which is
/// when a full run starts. The resolution is how often <see cref="Update"/> is called.
/// </summary>
public sealed class LevelTimer(TimeProvider clock)
{
    // The game's own timer is zero when a level has just been loaded from its start.
    private static readonly TimeSpan FreshLevelGameTime = TimeSpan.FromSeconds(1);

    private GameState _previousState = GameState.Other;
    private TimeSpan? _previousGameTime;
    private readonly LoadRemovedStopwatch _stopwatch = new(clock);

    public LevelTimerStatus Status { get; private set; }

    /// <summary>The level of the current or last attempt.</summary>
    public GameLevel Level { get; private set; } = GameLevel.None;

    /// <summary>How many people were playing when the attempt started.</summary>
    public int Players { get; private set; }

    /// <summary>False once the display settings have broken the speedrun rules during the attempt.</summary>
    public bool IsValid { get; private set; } = true;

    public TimeSpan Time => _stopwatch.Elapsed;

    public LevelTimerEvent Update(GameState state, in GameSnapshot game)
    {
        bool loading = state == GameState.InLoadScreen;
        bool loadFinished = _previousState == GameState.InLoadScreen && !loading;
        _previousState = state;
        bool gameTimerStarted = _previousGameTime == TimeSpan.Zero && game.GameTime > TimeSpan.Zero;
        _previousGameTime = game.GameTime;

        bool firstLevel = game.AreaCode == RunRules.FirstAreaCode;
        bool freshStart = firstLevel
            ? gameTimerStarted
            : loadFinished && state != GameState.InEndScreen && game.GameTime < FreshLevelGameTime;
        if (freshStart)
        {
            Start(game);
            return LevelTimerEvent.Started;
        }

        if (Status != LevelTimerStatus.Running)
            return LevelTimerEvent.None;

        IsValid &= game.HasValidDisplaySettings;

        // The first level has been restarted and its timer has yet to start again.
        if (RunRules.IsAtFirstLevelStart(game))
            return Cancel();

        if (state == GameState.InEndScreen)
        {
            _stopwatch.Pause();
            Status = LevelTimerStatus.Finished;
            return LevelTimerEvent.Finished;
        }

        if (state == GameState.InMainMenu)
            return Cancel();

        if (loading)
            _stopwatch.Pause();
        else
            _stopwatch.Resume();

        return LevelTimerEvent.None;
    }

    /// <summary>Marks the attempt under way as not counting, for a reason the game does not show.</summary>
    public void Invalidate()
    {
        if (Status == LevelTimerStatus.Running)
            IsValid = false;
    }

    private LevelTimerEvent Cancel()
    {
        _stopwatch.Pause();
        Status = LevelTimerStatus.Idle;
        return LevelTimerEvent.Cancelled;
    }

    private void Start(in GameSnapshot game)
    {
        Status = LevelTimerStatus.Running;
        Level = game.Level;
        Players = game.PlayerCount;
        IsValid = game.HasValidDisplaySettings;
        _stopwatch.Restart();
    }
}
