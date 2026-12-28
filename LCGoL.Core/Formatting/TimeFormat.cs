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

    /// <summary>Reads a time written as speedrun times are: 7.473, 1:47.576 or 1:02:03.004.</summary>
    public static bool TryParse(string text, out TimeSpan time)
    {
        time = default;
        var parts = text.Split(':');
        if (parts.Length > 3
            || !decimal.TryParse(parts[parts.Length - 1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds))
        {
            return false;
        }

        int minutes = 0;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value > 9999)
                return false;

            minutes = minutes * 60 + value;
        }

        if (seconds > 999999 || (parts.Length > 1 && seconds >= 60))
            return false;

        time = TimeSpan.FromMinutes(minutes) + TimeSpan.FromMilliseconds((long)(seconds * 1000));
        return time > TimeSpan.Zero;
    }

    /// <summary>A comparison with another time: +1.250 or -0.480.</summary>
    public static string ToDifferenceString(this TimeSpan difference) =>
        (difference < TimeSpan.Zero ? "-" : "+") + difference.Duration().ToTimerString();
}
