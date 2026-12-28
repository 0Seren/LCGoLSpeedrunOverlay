using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;

namespace LCGoL.Core.Recording;

/// <summary>A finished attempt, as far as filing its video goes.</summary>
public sealed record RecordedAttempt(GameLevel Level, int Players, TimeSpan Time, DateTimeOffset Date, bool IsValid);

/// <summary>
/// The kept videos: for each level the latest few in <c>Recent</c> and the fastest few valid ones in
/// <c>PBs</c>. A video in both takes its space once. Only files named the way they are named here are ever
/// deleted, so renaming a video keeps it for good.
/// </summary>
public sealed partial class VideoLibrary(string root)
{
    public const int KeptOfEach = 3;
    private const string Recent = "Recent";
    private const string Best = "PBs";

    private sealed record Video(string Folder, string Name, TimeSpan Time, string Date, long Size, bool InRecent, bool InBest);

    /// <summary>Where a video is written while it is being recorded.</summary>
    public string NewWorkingPath() => Path.Combine(root, ".recording", $"{Guid.NewGuid():N}.mp4");

    /// <summary>The space the videos take.</summary>
    public long TotalSize() => All().Sum(video => video.Size);

    /// <summary>Files a finished video, then removes what is no longer wanted.</summary>
    /// <param name="limit">The most all the videos may take, in bytes.</param>
    public void Keep(string video, RecordedAttempt run, long limit)
    {
        var level = Path.Combine(root, "ILs", run.Level.FullName() + (run.Players > 1 ? " (Co-op)" : ""));
        var name = NameFor(run);
        var recent = Path.Combine(level, Recent, name);
        Directory.CreateDirectory(Path.Combine(level, Recent));
        Directory.CreateDirectory(Path.Combine(level, Best));
        File.Move(video, recent, overwrite: true);

        if (run.IsValid)
            Link(recent, Path.Combine(level, Best, name));

        var videos = All().ToList();
        foreach (var old in videos.Where(v => v.Folder == level && v.InBest)
                     .OrderBy(v => v.Time).ThenBy(v => v.Date, StringComparer.Ordinal).Skip(KeptOfEach))
        {
            TryDelete(Path.Combine(level, Best, old.Name));
        }

        foreach (var old in videos.Where(v => v.Folder == level && v.InRecent)
                     .OrderByDescending(v => v.Date, StringComparer.Ordinal).Skip(KeptOfEach))
        {
            TryDelete(Path.Combine(level, Recent, old.Name));
        }

        Trim(limit, level, name);
    }

    private static string NameFor(RecordedAttempt run)
    {
        var time = run.Time;
        var date = run.Date.ToLocalTime().ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);
        return $"{(int)time.TotalMinutes}m{time.Seconds:00}.{time.Milliseconds:000}s {date}{(run.IsValid ? "" : " invalid")}.mp4";
    }

    /// <summary>
    /// Deletes until within the limit: the oldest of the videos that are only recent, then the lowest placed
    /// best ones. The video just saved stays.
    /// </summary>
    private void Trim(long limit, string keepFolder, string keepName)
    {
        var videos = All().ToList();
        long total = videos.Sum(v => v.Size);
        if (total <= limit)
            return;

        var rank = videos.Where(v => v.InBest)
            .GroupBy(v => v.Folder)
            .SelectMany(folder => folder.OrderBy(v => v.Time).Select((video, place) => (video, place)))
            .ToDictionary(pair => pair.video, pair => pair.place);

        foreach (var video in videos
                     .Where(v => v.Folder != keepFolder || v.Name != keepName)
                     .OrderBy(v => v.InBest)
                     .ThenByDescending(v => rank.GetValueOrDefault(v))
                     .ThenBy(v => v.Date, StringComparer.Ordinal))
        {
            // The space comes back only once both names are gone.
            bool gone = (!video.InRecent || TryDelete(Path.Combine(video.Folder, Recent, video.Name)))
                        & (!video.InBest || TryDelete(Path.Combine(video.Folder, Best, video.Name)));
            if (gone)
                total -= video.Size;

            if (total <= limit)
                return;
        }
    }

    /// <summary>False if the video is in use, being watched say. It is tried again after the next recording.</summary>
    private static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private IEnumerable<Video> All()
    {
        var levels = Path.Combine(root, "ILs");
        if (!Directory.Exists(levels))
            yield break;

        foreach (var level in Directory.EnumerateDirectories(levels))
        {
            var found = new Dictionary<string, Video>(StringComparer.OrdinalIgnoreCase);
            foreach (var folder in (string[])[Recent, Best])
            {
                var path = Path.Combine(level, folder);
                if (!Directory.Exists(path))
                    continue;

                foreach (var file in new DirectoryInfo(path).EnumerateFiles("*.mp4"))
                {
                    var match = OurName().Match(file.Name);
                    if (!match.Success)
                        continue;

                    var video = found.GetValueOrDefault(file.Name) ?? new Video(level, file.Name,
                        TimeSpan.FromMinutes(int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
                        + TimeSpan.FromSeconds(double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)),
                        match.Groups[3].Value, file.Length, false, false);
                    found[file.Name] = folder == Recent ? video with { InRecent = true } : video with { InBest = true };
                }
            }

            foreach (var video in found.Values)
                yield return video;
        }
    }

    /// <summary>A second name for the same file, or a copy where the drive cannot do that.</summary>
    private static void Link(string existing, string added)
    {
        File.Delete(added);
        if (!OperatingSystem.IsWindows() || !CreateHardLink(added, existing, 0))
            File.Copy(existing, added);
    }

    [LibraryImport("kernel32", EntryPoint = "CreateHardLinkW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateHardLink(string name, string existing, nint security);

    [GeneratedRegex(@"^(\d+)m(\d\d\.\d{3})s (\d{4}-\d\d-\d\d \d\d-\d\d-\d\d)(?: invalid)?\.mp4$")]
    private static partial Regex OurName();
}
