namespace LCGoL.Core.Recording;

/// <summary>
/// Picks which presented frames to record, so that no more than 60 a second are taken. The game hands frames
/// over unevenly even when the screen shows them evenly, several close together at times, so this limits
/// the average and not the space between two frames.
/// </summary>
public sealed class FramePacer
{
    private const long Interval = RecordingClock.PerSecond / 60;
    private const long Burst = 3 * Interval;

    private long _due = long.MinValue / 2;

    public bool Take(long now)
    {
        if (now < _due - Burst)
            return false;

        // Time that passed without frames is not saved up.
        _due = Math.Max(_due, now - Interval) + Interval;
        return true;
    }
}
