using System.Globalization;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;

namespace LCGoL.Core.Recording;

/// <summary>Where the videos of level attempts are and what they are called.</summary>
public static class VideoFiles
{
    public const string Recent = "Recent";
    public const string Best = "PBs";

    private const string DateFormat = "yyyy-MM-dd HH-mm-ss";

    /// <param name="chosen">The folder from the settings, if any.</param>
    public static string Root(string? chosen) => chosen is { Length: > 0 }
        ? chosen
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "LCGoL");

    public static string LevelFolder(string root, GameLevel level, bool coop) =>
        Path.Combine(root, "ILs", level.FullName() + (coop ? " (Co-op)" : ""));

    /// <param name="date">When the video was saved, which is a little after the level was finished.</param>
    public static string Name(TimeSpan time, DateTimeOffset date, bool isValid) =>
        TimePart(time) + date.ToLocalTime().ToString(DateFormat, CultureInfo.InvariantCulture)
        + (isValid ? "" : " invalid") + ".mp4";

    /// <summary>The video of an attempt, or null if there is none, or it was renamed or has made way for others.</summary>
    /// <param name="finished">When the level was finished.</param>
    /// <param name="listed">
    /// The files found in each folder so far. Pass the same one for many attempts, so that each folder is read once.
    /// </param>
    public static string? Find(string root, GameLevel level, bool coop, TimeSpan time, DateTimeOffset finished,
        IDictionary<string, string[]>? listed = null)
    {
        listed ??= new Dictionary<string, string[]>();
        var timePart = TimePart(time);
        string? found = null;
        var nearest = TimeSpan.FromDays(1); // The time is to the millisecond, so this only settles ties.
        foreach (var folder in new[] { Best, Recent })
        {
            var path = Path.Combine(LevelFolder(root, level, coop), folder);
            if (!listed.TryGetValue(path, out var files))
                listed[path] = files = Directory.Exists(path) ? Directory.GetFiles(path, "*.mp4") : [];

            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                if (!name.StartsWith(timePart, StringComparison.OrdinalIgnoreCase))
                    continue;

                var date = name.Substring(timePart.Length);
                if (date.Length < DateFormat.Length || !DateTime.TryParseExact(date.Substring(0, DateFormat.Length), DateFormat,
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var saved))
                {
                    continue;
                }

                var apart = (saved - finished.LocalDateTime).Duration();
                if (apart < nearest)
                {
                    nearest = apart;
                    found = file;
                }
            }
        }

        return found;
    }

    private static string TimePart(TimeSpan time) => $"{(int)time.TotalMinutes}m{time.Seconds:00}.{time.Milliseconds:000}s ";
}
