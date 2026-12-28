namespace LCGoL.Core.Timing;

/// <summary>A stopwatch that can be held while the game loads.</summary>
internal sealed class LoadRemovedStopwatch(TimeProvider clock)
{
    private TimeSpan _counted;
    private long? _countingSince;

    public TimeSpan Elapsed => _countingSince is { } since ? _counted + clock.GetElapsedTime(since) : _counted;

    public void Restart()
    {
        _counted = TimeSpan.Zero;
        _countingSince = clock.GetTimestamp();
    }

    public void Pause()
    {
        _counted = Elapsed;
        _countingSince = null;
    }

    public void Resume() => _countingSince ??= clock.GetTimestamp();
}
