using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;

namespace LCGoL.Core.Tests;

public class StandingsTests
{
    private static readonly Board Board = new(GameLevel.SpiderTomb, PlayerMode.Solo, RunCategory.AnyPercent);

    private static RunRecord Run(string runner, long milliseconds, bool valid = true) => new()
    {
        Level = Board.Level,
        Mode = Board.Mode,
        Category = Board.Category,
        TimeMilliseconds = milliseconds,
        Date = DateTimeOffset.UnixEpoch,
        RunnerId = runner,
        RunnerName = runner,
        IsValid = valid,
    };

    [Fact]
    public void RanksEachRunnersBestValidRun()
    {
        var standings = Leaderboard.Standings(
            [Run("a", 3000), Run("b", 2000), Run("a", 1000), Run("b", 500, valid: false)], Board);

        Assert.Equal([(1, "a", 1000L), (2, "b", 2000L)],
            standings.Select(s => (s.Position, s.Run.RunnerId, s.Run.TimeMilliseconds)));
    }

    [Fact]
    public void ARunnerBelowTheTopTakesTheLastRow()
    {
        var standings = Leaderboard.Standings([Run("a", 1), Run("b", 2), Run("c", 3), Run("d", 4)], Board);

        Assert.Equal([1, 4], Leaderboard.Rows(standings, 2, "d").Select(row => row.Position));
        Assert.Equal([1, 2], Leaderboard.Rows(standings, 2, "a").Select(row => row.Position));
    }

    [Fact]
    public void ASlowerLatestRunIsShownAsWellAsTheBest()
    {
        var standings = Leaderboard.Standings([Run("a", 10), Run("me", 20), Run("c", 30)], Board);

        var rows = Leaderboard.Rows(standings, 5, "me", Run("me", 25));

        Assert.Equal([(1, 10L), (2, 20L), (null, 25L), (3, 30L)],
            rows.Select(row => (row.Position, row.Run.TimeMilliseconds)));
        Assert.Equal(3, Leaderboard.Rows(standings, 5, "me", Run("me", 20)).Count);
    }
}
