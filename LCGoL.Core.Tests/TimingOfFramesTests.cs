using LCGoL.Core.Recording;

namespace LCGoL.Core.Tests;

public class TimingOfFramesTests
{
    private const long Frame = RecordingClock.PerSecond / 60;

    private static long Slot(long? time) => (time!.Value + Frame / 2) / Frame;

    [Fact]
    public void UnevenHandOversFillEveryPlaceInOrder()
    {
        var pacer = new FramePacer();
        var timeline = new VideoTimeline();
        // 60 a second on average, each up to 12 ms early or late.
        long[] wobble = [0, -12, 9, 11, -8, 0, 12, -12];

        for (int i = 0; i < 600; i++)
        {
            long time = i * Frame + wobble[i % wobble.Length] * 10_000 + 200_000;
            Assert.True(pacer.Take(time));
            Assert.Equal(i, Slot(timeline.Place(time - 200_000)));
        }

        Assert.Equal(0, timeline.Missing);
    }

    [Fact]
    public void AStallLeavesAGap()
    {
        var timeline = new VideoTimeline();
        timeline.Place(0);

        Assert.Equal(30, Slot(timeline.Place(30 * Frame)));
        Assert.Equal((29, 29), (timeline.Missing, timeline.LongestGap));
    }

    [Fact]
    public void AFasterScreenIsCutToSixtyFramesASecond()
    {
        var pacer = new FramePacer();

        int taken = Enumerable.Range(0, 1200).Count(i => pacer.Take(i * Frame / 2));

        Assert.InRange(taken, 600, 605);
    }
}
