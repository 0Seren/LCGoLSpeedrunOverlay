using LCGoL.Core.Formatting;

namespace LCGoL.Core.Tests;

public class TimeFormatTests
{
    [Theory]
    [InlineData(5, "0.005")]
    [InlineData(7473, "7.473")]
    [InlineData(107576, "1:47.576")]
    [InlineData(3723004, "1:02:03.004")]
    public void Formats_speedrun_times(int milliseconds, string expected) =>
        Assert.Equal(expected, TimeSpan.FromMilliseconds(milliseconds).ToTimerString());
}
