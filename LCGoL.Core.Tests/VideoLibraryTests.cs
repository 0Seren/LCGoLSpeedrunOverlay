using LCGoL.Core.Game;
using LCGoL.Core.Recording;

namespace LCGoL.Core.Tests;

public sealed class VideoLibraryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("lcgol-videos").FullName;
    private readonly VideoLibrary _library;
    private int _count;

    public VideoLibraryTests() => _library = new(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Keep(int seconds, long limit = 1_000_000, bool valid = true, GameLevel level = GameLevel.SpiderTomb)
    {
        var video = _library.NewWorkingPath();
        Directory.CreateDirectory(Path.GetDirectoryName(video)!);
        File.WriteAllBytes(video, new byte[100]);
        var date = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddMinutes(_count++);
        _library.Keep(video, new RecordedAttempt(level, 1, TimeSpan.FromSeconds(seconds), date, valid), limit);
    }

    /// <summary>The times, in seconds, of the videos in one folder.</summary>
    private int[] In(string folder, string level = "Spider Tomb") =>
    [
        .. Directory.EnumerateFiles(Path.Combine(_root, "ILs", level, folder))
            .Select(file => int.Parse(Path.GetFileName(file).Split('m', '.')[1])).Order(),
    ];

    [Fact]
    public void KeepsTheLatestAndTheFastest()
    {
        foreach (int seconds in (int[])[30, 10, 20, 40, 50, 45])
            Keep(seconds);

        Assert.Equal([40, 45, 50], In("Recent"));
        Assert.Equal([10, 20, 30], In("PBs"));
        Assert.Equal(600, _library.TotalSize());
    }

    [Fact]
    public void FindsTheVideoOfAnAttempt()
    {
        Keep(10);
        Keep(10); // The same time again, a minute later.
        Keep(20, valid: false);
        var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        string? Find(int seconds, int finishedAt, bool coop = false) => VideoFiles.Find(_root, GameLevel.SpiderTomb, coop,
            TimeSpan.FromSeconds(seconds), start.AddSeconds(finishedAt));

        var date = start.AddMinutes(1).ToLocalTime().ToString("yyyy-MM-dd HH-mm-ss");
        Assert.Equal($"0m10.000s {date}.mp4", Path.GetFileName(Find(10, 55)));
        Assert.NotEqual(Find(10, -5), Find(10, 55));
        Assert.EndsWith(" invalid.mp4", Find(20, 115));
        Assert.Null(Find(30, 0));
        Assert.Null(Find(10, 0, coop: true));
        Assert.Null(Find(10, 3 * 24 * 60 * 60));
    }

    [Fact]
    public void ReadsEachFolderOnceForManyAttempts()
    {
        Keep(10);
        Keep(20);
        var listed = new Dictionary<string, string[]>();
        string? Find(int seconds) => VideoFiles.Find(_root, GameLevel.SpiderTomb, coop: false,
            TimeSpan.FromSeconds(seconds), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), listed);

        var first = Find(10);
        Assert.NotNull(first);
        Assert.Equal(2, listed.Count);

        // What was listed is used as it is, even for a file that has gone since.
        File.Delete(Find(20)!);
        Assert.NotNull(Find(20));
        Assert.Equal(first, Find(10));
    }

    [Fact]
    public void KeepsInvalidRunsOutOfTheBest()
    {
        Keep(10, valid: false);

        Assert.Equal([10], In("Recent"));
        Assert.Empty(In("PBs"));
    }

    [Fact]
    public void OverTheLimitDropsWhatIsOnlyRecentFirstAndNeverTheNewest()
    {
        foreach (int seconds in (int[])[10, 20, 30, 40])
            Keep(seconds);

        Keep(50, limit: 300, level: GameLevel.TempleGrounds);

        // The slowest of the four is only recent, so it goes first, then the third best.
        Assert.Equal([20], In("Recent"));
        Assert.Equal([10, 20], In("PBs"));
        Assert.Equal([50], In("Recent", "Temple Grounds"));
    }

    [Fact]
    public void LeavesRenamedVideosAlone()
    {
        Keep(10);
        var folder = Path.Combine(_root, "ILs", "Spider Tomb", "Recent");
        File.Move(Directory.GetFiles(folder)[0], Path.Combine(folder, "my favourite.mp4"));

        Keep(20, limit: 0);

        Assert.True(File.Exists(Path.Combine(folder, "my favourite.mp4")));
    }

    [Fact]
    public void KeepsToTheLimitAfterAFolderIsDeleted()
    {
        Keep(10);
        Directory.Delete(Path.Combine(_root, "ILs", "Spider Tomb", "Recent"), recursive: true);

        Keep(20, limit: 200, level: GameLevel.TempleGrounds);
        Keep(30, limit: 200, level: GameLevel.TempleGrounds);

        Assert.Empty(In("PBs"));
        Assert.Equal(200, _library.TotalSize());
    }

    [Fact]
    public void PassesOverAVideoThatIsBeingWatched()
    {
        Keep(10);
        Keep(20, level: GameLevel.TempleGrounds);
        var watched = Directory.GetFiles(Path.Combine(_root, "ILs", "Spider Tomb", "PBs"))[0];
        using (File.Open(watched, FileMode.Open, FileAccess.Read, FileShare.Read))
            Keep(30, limit: 200, level: GameLevel.TheSummoning);

        Assert.Equal([10], In("PBs"));
        Assert.Empty(In("PBs", "Temple Grounds"));
        Assert.Equal([30], In("Recent", "The Summoning"));
    }

    [Theory]
    [InlineData(5, null, null)]
    [InlineData(40, 720, 10)]
    [InlineData(200, 1080, 20)]
    [InlineData(3000, 1080, 30)]
    public void PlansByFreeSpace(long gigabytes, int? height, int? minutes)
    {
        var plan = RecordingRules.Decide(gigabytes * 1_000_000_000, 0, "Auto");

        Assert.Equal((height, minutes), (plan?.Height, (int?)plan?.Longest.TotalMinutes));
    }
}
