namespace LCGoL.Core.Recording;

/// <summary>
/// Places frames on the video's 60 a second grid. A frame's time is when the game handed it over, which
/// wobbles around when it was shown, so each frame simply takes the next place. Only when that drifts too far
/// from the clock, because frames are really missing or there are too many, is a gap left or a frame left out.
/// This keeps picture and sound within a twentieth of a second.
/// </summary>
public sealed class VideoTimeline
{
    private const int Tolerance = 3;

    private long _next;

    /// <summary>Gaps left so far, in frames, and the longest.</summary>
    public long Missing { get; private set; }

    public long LongestGap { get; private set; }

    /// <param name="time">Since the first frame, on <see cref="RecordingClock"/>.</param>
    /// <returns>When in the video the frame goes, or null to leave it out.</returns>
    public long? Place(long time)
    {
        long actual = (time * 60 + RecordingClock.PerSecond / 2) / RecordingClock.PerSecond;
        if (_next - actual > Tolerance)
            return null;

        long slot = _next;
        if (actual - slot >= Tolerance)
        {
            long gap = actual - slot;
            Missing += gap;
            LongestGap = Math.Max(LongestGap, gap);
            slot = actual;
        }

        _next = slot + 1;
        return slot * RecordingClock.PerSecond / 60;
    }
}
