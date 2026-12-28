using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// The boards of the level just completed and of the one coming, side by side, from the Level Complete
/// screen until the next level has loaded.
/// </summary>
internal sealed class LeaderboardPanel(ResultsScreen results, RunRecorder runs) : IWidget
{
    private const int Rows = 5;
    private const int LongestName = 18;

    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        if (results.Completed is { } completed)
            DrawBoard(canvas, ScreenLayout.PreviousBoard(canvas.Width, canvas.Height), completed.Level, completed.Players, completed);

        if (results.Upcoming != GameLevel.None)
            DrawBoard(canvas, ScreenLayout.NextBoard(canvas.Width, canvas.Height), results.Upcoming, results.Players, null);
    }

    /// <param name="completed">Set for the board of the level just completed.</param>
    private void DrawBoard(in Canvas canvas, Rectangle area, GameLevel level, int players, CompletedLevel? completed)
    {
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int left = area.Left + 10;
        int y = area.Top + 8;
        int width = area.Right - area.Left;
        int time = left + width / 12;
        int detail = left + width * 3 / 10;
        int note = left + width * 7 / 10;

        var standings = runs.Standings(level, players);
        var own = standings.FirstOrDefault(standing => standing.Run.RunnerId == runs.RunnerId);
        var latest = completed?.Result?.Run;

        canvas.Text($"{(completed is null ? "Next" : "Completed")}: {level.FullName()}", left, y, Colors.White);
        y += lineHeight * 3 / 2;

        // The next level has no run yet, but keeps the line so the two boards stay level.
        if (completed is not null)
            DrawThisRun(canvas, completed.Result, left, detail, width / 4, y);
        y += lineHeight;

        canvas.Text("Your best", left, y, Colors.Grey);
        canvas.Text(own.Run is null ? "-" : own.Run.Time.ToTimerString(), detail, y, Colors.Blue);
        if (own.Run is not null)
            canvas.Text($"#{own.Position} of {standings.Count}", detail + width / 4, y, MedalColor(own.Position));
        y += lineHeight * 3 / 2;

        if (standings.Count == 0)
            canvas.Text("No times yet", left, y, Colors.Grey);

        foreach (var row in Leaderboard.Rows(standings, Rows, runs.RunnerId, latest))
        {
            bool mine = row.Run.RunnerId == runs.RunnerId;
            uint placeColor = row.Position is { } place ? MedalColor(place) : Colors.Red;
            uint color = row.Position is null ? Colors.Red : mine ? Colors.Blue : placeColor;

            canvas.Text(row.Position is { } position ? $"{position}." : "-", left, y, placeColor);
            canvas.Text(row.Run.Time.ToTimerString(), time, y, color);
            canvas.Text(Shortened(row.Run.RunnerName), detail, y, color);

            if (row.Position is null)
                canvas.Text("this run", note, y, Colors.Red);
            else if (!row.Submitted)
                canvas.Text("not submitted", note, y, Colors.Grey);
            else if (row.Run.VideoUrl is null)
                canvas.Text("unverified", note, y, Colors.Grey);

            y += lineHeight;
        }

        if (completed is not null && IsNewBest(completed.Result, own))
            DrawCelebration(canvas, area);
    }

    private static void DrawThisRun(in Canvas canvas, RunResult? result, int left, int time, int column, int y)
    {
        canvas.Text("This run", left, y, Colors.Grey);
        if (result is null)
        {
            canvas.Text("not timed", time, y, Colors.Grey);
            return;
        }

        bool slower = result.PreviousBest is { } previous && result.Run.Time > previous;
        uint color = !result.Run.IsValid || slower ? Colors.Red : result.IsImprovement ? Colors.Blue : Colors.White;
        canvas.Text(result.Run.Time.ToTimerString(), time, y, color);

        if (!result.Run.IsValid)
            canvas.Text("INVALID", time + column, y, Colors.Red);
        else if (result.PreviousBest is not { } best)
            canvas.Text("first clear", time + column, y, Colors.Green);
        else
            canvas.Text((result.Run.Time - best).ToDifferenceString(), time + column, y,
                result.IsImprovement ? Colors.Green : Colors.Red);
    }

    /// <summary>The run beat an earlier time, and nothing published for the runner is faster.</summary>
    private static bool IsNewBest(RunResult? result, Standing own) =>
        result is { IsImprovement: true } && own.Run?.TimeMilliseconds == result.Run.TimeMilliseconds;

    /// <summary>A flashing banner over the board, with lights running round the two.</summary>
    private static void DrawCelebration(in Canvas canvas, Rectangle board)
    {
        const int LightsApart = 24;
        long now = Environment.TickCount64;
        bool flash = now / 250 % 2 == 0;

        var banner = new Rectangle(board.Left, board.Top - canvas.Height / 22, board.Right, board.Top);
        canvas.Fill(banner, flash ? Colors.Gold : Colors.Blue);
        canvas.Heading("NEW PERSONAL BEST!", banner.Left + (banner.Right - banner.Left) / 6,
            banner.Top + canvas.Height / 140, Colors.PanelBackground);

        int width = board.Right - board.Left;
        int height = board.Bottom - banner.Top;
        int around = 2 * (width + height);
        int size = Math.Max(4, canvas.Height / 180);

        int light = 0;
        for (int at = (int)(now / 12 % LightsApart); at < around; at += LightsApart, light++)
        {
            var (x, y) =
                at < width ? (board.Left + at, banner.Top) :
                at < width + height ? (board.Right, banner.Top + at - width) :
                at < 2 * width + height ? (board.Right - (at - width - height), board.Bottom) :
                (board.Left, board.Bottom - (at - 2 * width - height));

            // Alternating colours travel with the lights.
            bool gold = (light - (now / 12 / LightsApart)) % 2 == 0;
            canvas.Fill(new(x - size / 2, y - size / 2, x + size / 2, y + size / 2), gold ? Colors.Gold : Colors.White);
        }
    }

    private static uint MedalColor(int position) => position switch
    {
        1 => Colors.Gold,
        2 => Colors.Silver,
        3 => Colors.Bronze,
        _ => Colors.White,
    };

    private static string Shortened(string name) => name.Length <= LongestName ? name : name[..LongestName];
}
