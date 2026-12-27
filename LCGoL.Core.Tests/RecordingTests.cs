using LCGoL.Core.Game;
using LCGoL.Core.Recording;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Tests;

public class RecordingTests
{
    private const long Second = RecordingClock.PerSecond;
    private readonly LevelRecording _recording = new();

    private RecordingStep Update(LevelTimerEvent timerEvent, long seconds, GameState state = GameState.InLevel) =>
        _recording.Update(timerEvent, state, seconds * Second);

    [Fact]
    public void KeepsAFinishedAttemptAndHoldsTheResult()
    {
        Assert.True(Update(LevelTimerEvent.Started, 1).Start);
        var finished = Update(LevelTimerEvent.Finished, 100, GameState.InEndScreen);
        Assert.Equal((null, 105 * Second), (finished.End, finished.FinishedUntil));
        Assert.Null(Update(LevelTimerEvent.None, 101, GameState.InEndScreen).End);

        var end = Update(LevelTimerEvent.None, 102, GameState.InLoadScreen).End;

        Assert.Equal(new RecordingEnd(true, 105 * Second), end);
    }

    [Fact]
    public void StopsAfterTheResultHasBeenShown()
    {
        Update(LevelTimerEvent.Started, 1);
        Update(LevelTimerEvent.Finished, 100, GameState.InEndScreen);

        Assert.True(Update(LevelTimerEvent.None, 105, GameState.InEndScreen).End?.Keep);
        Assert.False(_recording.IsRecording);
    }

    [Fact]
    public void ThrowsAwayARestartAndBeginsAgain()
    {
        Update(LevelTimerEvent.Started, 1);

        var step = Update(LevelTimerEvent.Started, 30);

        Assert.False(step.End?.Keep);
        Assert.True(step.Start);
    }

    [Theory]
    [InlineData(LevelTimerEvent.Cancelled, 30)]
    [InlineData(LevelTimerEvent.None, 1202)]
    public void ThrowsAwayWhatIsGivenUpOrTooLong(LevelTimerEvent timerEvent, long at)
    {
        Update(LevelTimerEvent.Started, 1);

        Assert.False(Update(timerEvent, at).End?.Keep);
    }

    [Fact]
    public unsafe void CarriesMessagesInOrderAndSaysWhenFull()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var name = $"lcgol-test-{Guid.NewGuid():N}";
        Assert.Null(FrameChannel.TryOpen(name, 2, 16));
        using var reader = FrameChannel.Create(name, 2, 16);
        using var writer = FrameChannel.TryOpen(name, 2, 16)!;

        for (int i = 1; i <= 2; i++)
        {
            Assert.True(writer.TryReserve(out byte* payload));
            payload[0] = (byte)i;
            writer.Publish(new Message { Kind = MessageKind.Frame, PayloadLength = 1, Time = i });
        }

        Assert.False(writer.TryReserve(out _));
        for (int i = 1; i <= 2; i++)
        {
            Assert.True(reader.TryPeek(out var message, out byte* payload));
            Assert.Equal((i, (byte)i), (message.Time, payload[0]));
            reader.Advance();
        }

        Assert.False(reader.TryPeek(out _, out _));
        Assert.True(writer.TryReserve(out _));
    }
}
