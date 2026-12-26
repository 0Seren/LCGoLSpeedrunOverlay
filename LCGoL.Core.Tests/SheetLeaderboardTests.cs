using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;

namespace LCGoL.Core.Tests;

public sealed class SheetLeaderboardTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory().FullName;
    private readonly Runner _local = new("76561197960265729", "Me");
    private readonly List<string> _problems = [];

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private IReadOnlyList<RunRecord> Parse(string csv) => SheetCsv.Parse(csv, _local, _problems.Add);

    [Fact]
    public void ReadsColumnsByName()
    {
        var runs = Parse("Runner,Time,Level,Video\r\n\"Smith, \"\"J\"\"\",1:02.5,the mirrors wake,\r\nme,7.473,3,x\r\n");

        Assert.Equal(("Smith, \"J\"", 62500L, GameLevel.TheMirrorsWake, null),
            (runs[0].RunnerName, runs[0].TimeMilliseconds, runs[0].Level, runs[0].VideoUrl));
        Assert.Equal((_local.Id, GameLevel.SpiderTomb), (runs[1].RunnerId, runs[1].Level));
        Assert.Empty(_problems);
    }

    [Fact]
    public void SkipsRowsItCannotRead()
    {
        var runs = Parse("Level,Time,Runner\nNowhere,1.0,a\n3,soon,b\n3,1:75.0,c\n3,2.0,d\n,,\n");

        Assert.Equal("d", Assert.Single(runs).RunnerName);
        Assert.Equal(3, _problems.Count);
    }

    [Fact]
    public void RejectsAPageThatIsNotTheSheet() =>
        Assert.Throws<FormatException>(() => Parse("<!DOCTYPE html><html>Sign in</html>"));

    [Fact]
    public async Task KeepsTheLastGoodCopyForWhenTheSheetCannotBeReached()
    {
        var cache = Path.Combine(_directory, "cache.csv");
        var online = new SheetLeaderboard(
            () => Task.FromResult<string?>("Level,Time,Runner\n3,2.0,a\n"), cache, _local, TimeProvider.System, _problems.Add);
        online.Refresh();
        await online.Completion;

        var offline = new SheetLeaderboard(
            () => throw new HttpRequestException("offline"), cache, _local, TimeProvider.System, _problems.Add);
        offline.Refresh();
        await offline.Completion;

        Assert.Single(offline.Entries);
    }

    [Fact]
    public async Task MarksABetterTimeThatIsOnlyOnThisPc()
    {
        var history = new RunHistory(Path.Combine(_directory, "runs.jsonl"), e => _problems.Add(e.Message));
        var published = new SheetLeaderboard(
            () => Task.FromResult<string?>($"Level,Time,Runner\n3,5.0,{_local.Name}\n3,4.0,a\n"),
            Path.Combine(_directory, "cache.csv"), _local, TimeProvider.System, _problems.Add);
        published.Refresh();
        await published.Completion;
        var runs = new RunRecorder(history, _local, TimeProvider.System, published);

        history.Add(published.Entries[0] with { TimeMilliseconds = 3000 });
        await history.Completion;

        var standings = runs.Standings(GameLevel.SpiderTomb, 1);
        Assert.Equal([(_local.Id, false), ("name:A", true)], standings.Select(s => (s.Run.RunnerId, s.Submitted)));
    }
}
