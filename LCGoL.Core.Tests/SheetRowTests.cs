using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;

namespace LCGoL.Core.Tests;

public class SheetRowTests
{
    [Fact]
    public void A_copied_row_is_one_the_sheet_understands()
    {
        var run = new RunRecord
        {
            Level = GameLevel.TheMirrorsWake,
            Mode = PlayerMode.Coop,
            Category = RunCategory.AnyPercent,
            TimeMilliseconds = 192_924,
            Date = new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero),
            RunnerId = "76561190000000000",
            RunnerName = "Some, One",
            IsValid = true,
        };

        // Pasting puts each value in its own cell, which the sheet then gives back as CSV.
        var cells = SheetRow.For(run).Split('\t').Select(cell => $"\"{cell}\"");
        var csv = "Level,Mode,Category,Time,Runner,SteamID,Date,Video\n" + string.Join(",", cells);
        var read = Assert.Single(SheetCsv.Parse(csv, new Runner("", ""), row => Assert.Fail(row)));

        Assert.Equal(run.Board, read.Board);
        Assert.Equal((run.Time, run.RunnerId, run.RunnerName), (read.Time, read.RunnerId, read.RunnerName));
        Assert.Null(read.VideoUrl);
    }
}
