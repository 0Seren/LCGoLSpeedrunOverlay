using System.Globalization;

namespace LCGoL.Core.Formatting;

public static class TimeFormat
{
    /// <summary>Formats as speedrun times are written: 7.473, 1:47.576 or 1:02:03.004.</summary>
    public static string ToTimerString(this TimeSpan time)
    {
        string format = time.TotalHours >= 1 ? @"h\:mm\:ss\.fff"
            : time.TotalMinutes >= 1 ? @"m\:ss\.fff"
            : @"s\.fff";

        return time.ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>A comparison with another time: +1.250 or -0.480.</summary>
    public static string ToDifferenceString(this TimeSpan difference) =>
        (difference < TimeSpan.Zero ? "-" : "+") + difference.Duration().ToTimerString();
}
