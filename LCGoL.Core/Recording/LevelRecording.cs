using LCGoL.Core.Game;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Recording;

/// <summary>How a recording ends.</summary>
/// <param name="HoldUntil">On <see cref="RecordingClock"/>: hold the last picture until then.</param>
public readonly record struct RecordingEnd(bool Keep, long HoldUntil);

/// <summary>What to do with the recorder now. An end, if any, comes before a start.</summary>
public readonly record struct RecordingStep(RecordingEnd? End, bool Start);

/// <summary>
/// One video per finished level attempt: from the level timer starting until a few seconds into the Level
/// Complete screen. Attempts given up, or too long to be worth keeping, are thrown away.
/// </summary>
public sealed class LevelRecording
{
    private const long ResultShown = 5 * RecordingClock.PerSecond;
    private const long Longest = 20 * 60 * RecordingClock.PerSecond;

    private long _started;
    private long? _finished;

    public bool IsRecording { get; private set; }

    public RecordingStep Update(LevelTimerEvent timerEvent, GameState state, long now)
    {
        RecordingEnd? end = null;

        if (IsRecording)
        {
            if (_finished is { } finished)
            {
                // Skipping the screen quickly must still leave the result up long enough to read.
                if (state != GameState.InEndScreen || now >= finished + ResultShown
                    || timerEvent == LevelTimerEvent.Started)
                {
                    end = Stop(keep: true, finished + ResultShown);
                }
            }
            else if (timerEvent == LevelTimerEvent.Finished)
            {
                _finished = now;
            }
            else if (timerEvent is LevelTimerEvent.Cancelled or LevelTimerEvent.Started || now - _started > Longest)
            {
                end = Stop(keep: false, now);
            }
        }

        if (timerEvent != LevelTimerEvent.Started)
            return new(end, false);

        IsRecording = true;
        _started = now;
        _finished = null;
        return new(end, true);
    }

    private RecordingEnd Stop(bool keep, long holdUntil)
    {
        IsRecording = false;
        return new(keep, holdUntil);
    }
}
