using System.Runtime.Versioning;
using LCGoL.Core.Display;
using LCGoL.Core.Formatting;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Tests;

[SupportedOSPlatform("windows")]
public class RunViewTests
{
    private readonly string _name = $"lcgol-tests-{Guid.NewGuid():N}";

    private static readonly RunView Run = new()
    {
        Status = FullRunStatus.Running,
        Rows =
        [
            new("Light", TimeSpan.FromSeconds(200), TimeSpan.FromSeconds(190)),
            new("Skipped", null, TimeSpan.FromSeconds(300)),
            new("New", null, null),
        ],
        Completed = 2,
        Time = TimeSpan.FromSeconds(250),
        CurrentSplitTime = TimeSpan.FromSeconds(50),
    };

    [Theory]
    [InlineData(0, 14, 0)]
    [InlineData(2, 14, 0)]
    [InlineData(3, 14, 1)]
    [InlineData(14, 14, 10)]
    [InlineData(1, 2, 0)]
    public void Shows_the_splits_around_the_current_one(int completed, int total, int first) =>
        Assert.Equal(first, RunView.FirstShown(completed, total));

    [Fact]
    public void A_run_reaches_the_reader_whichever_side_starts_first()
    {
        using var reader = new RunChannel(_name);
        Assert.Null(reader.Read());

        using var writer = new RunChannel(_name);
        writer.Write(Run);

        var read = reader.Read();
        Assert.NotNull(read);
        Assert.Equal(Run.Rows, read.Rows);
        Assert.Equal(Run with { Rows = [] }, read with { Rows = [] });
    }

    [Fact]
    public void Time_goes_on_between_updates_only_while_it_is_ticking()
    {
        using var channel = new RunChannel(_name);
        channel.Write(Run with { IsTicking = true });
        Thread.Sleep(50);
        Assert.InRange(channel.Read()!.Time - Run.Time, TimeSpan.FromMilliseconds(40), TimeSpan.FromSeconds(2));

        channel.Write(Run);
        Thread.Sleep(50);
        Assert.Equal(Run.Time, channel.Read()!.Time);
    }

    [Fact]
    public void There_is_no_run_once_the_writer_has_gone()
    {
        using var reader = new RunChannel(_name);
        using (var writer = new RunChannel(_name))
        {
            writer.Write(Run);
            writer.WriteGone();
        }

        Assert.Null(reader.Read());
    }

    [Fact]
    public void There_is_no_run_when_the_writer_stops_answering()
    {
        using var channel = new RunChannel(_name);
        channel.Write(Run);
        Thread.Sleep(3100);
        Assert.Null(channel.Read());
    }

    [Fact]
    public async Task A_reader_never_sees_half_an_update()
    {
        using var writer = new RunChannel(_name);
        using var reader = new RunChannel(_name);
        writer.Write(Same(1));

        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var writing = Task.Run(() =>
        {
            for (int i = 1; !stop.IsCancellationRequested; i = i % 1000 + 1)
                writer.Write(Same(i));
        }, TestContext.Current.CancellationToken);

        while (!stop.IsCancellationRequested)
        {
            if (reader.Read() is { } run)
                Assert.All(run.Rows, row => Assert.Equal(run.Time, row.Time));
        }

        await writing;

        static RunView Same(int seconds)
        {
            var time = TimeSpan.FromSeconds(seconds);
            var row = new RunRow("Row", time, time);
            return new RunView { Time = time, Rows = [row, row, row, row] };
        }
    }

    [Theory]
    [InlineData("Temple of Light", "Light")]
    [InlineData("-temple grounds", "Grounds")]
    [InlineData("{Act 1} Xolotl's Stronghold", "Xolotl")]
    [InlineData("Final boss", "Final boss")]
    [InlineData("A much longer name", "A much longer.")]
    [InlineData("", "")]
    public void LiveSplit_names_are_shortened(string name, string expected) =>
        Assert.Equal(expected, LevelNames.ShortSplitName(name));
}
