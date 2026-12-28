using System.Globalization;
using System.Web.Script.Serialization;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Recording;

namespace LiveSplit.LCGoL;

/// <summary>What the overlay has saved about levels, read for showing. Nothing here changes any of it.</summary>
internal static class LevelTimes
{
    private static string RunsPath => Path.Combine(DataFolder.FullPath, "runs.jsonl");

    /// <summary>Every finished level, oldest first.</summary>
    public static IReadOnlyList<RunRecord> Load()
    {
        var runs = new List<RunRecord>();
        if (!File.Exists(RunsPath))
            return runs;

        // The overlay may be adding a run at this moment.
        using var file = new FileStream(RunsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file);
        var json = new JavaScriptSerializer();
        while (reader.ReadLine() is { } line)
        {
            if (TryRead(json, line) is { } run)
                runs.Add(run);
        }

        return runs;
    }

    /// <summary>The community's times, as the overlay last downloaded them. Empty if it has not.</summary>
    public static IReadOnlyList<RunRecord> Published()
    {
        try
        {
            var cache = Path.Combine(DataFolder.FullPath, "leaderboard-cache.csv");
            return File.Exists(cache)
                ? SheetCsv.Parse(File.ReadAllText(cache), new Runner("", ""), _ => { })
                : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
        {
            Log.Write($"The leaderboard could not be read: {e.Message}");
            return [];
        }
    }

    /// <param name="listed">Shared by all the runs looked up together, so that each folder is read once.</param>
    public static string? Video(RunRecord run, string? videoFolder, IDictionary<string, string[]> listed)
    {
        try
        {
            return VideoFiles.Find(VideoFiles.Root(videoFolder), run.Level, run.Mode == PlayerMode.Coop, run.Time,
                run.Date, listed);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null; // The drive may not be connected.
        }
    }

    // One damaged line must not hide the rest.
    private static RunRecord? TryRead(JavaScriptSerializer json, string line)
    {
        try
        {
            if (json.DeserializeObject(line) is not Dictionary<string, object> run)
                return null;

            return new RunRecord
            {
                Level = (GameLevel)Enum.Parse(typeof(GameLevel), (string)run["Level"]),
                Mode = (PlayerMode)Enum.Parse(typeof(PlayerMode), (string)run["Mode"]),
                Category = (RunCategory)Enum.Parse(typeof(RunCategory), (string)run["Category"]),
                TimeMilliseconds = Convert.ToInt64(run["TimeMilliseconds"], CultureInfo.InvariantCulture),
                Date = DateTimeOffset.Parse((string)run["Date"], CultureInfo.InvariantCulture),
                RunnerId = (string)run["RunnerId"],
                RunnerName = (string)run["RunnerName"],
                IsValid = (bool)run["IsValid"],
            };
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or KeyNotFoundException
                                      or InvalidCastException or FormatException or OverflowException)
        {
            return null;
        }
    }
}
