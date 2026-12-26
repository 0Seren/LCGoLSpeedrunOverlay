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
        if (results.Completed is not { } completed)
            return;

        DrawBoard(canvas, ScreenLayout.PreviousBoard(canvas.Width, canvas.Height), completed.Level, completed, true);

        if (completed.NextLevel != GameLevel.None)
            DrawBoard(canvas, ScreenLayout.NextBoard(canvas.Width, canvas.Height), completed.NextLevel, completed, false);
    }

    private void DrawBoard(in Canvas canvas, Rectangle area, GameLevel level, CompletedLevel completed, bool previous)
    {
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int left = area.Left + 10;
        int y = area.Top + 8;
        int width = area.Right - area.Left;
        int time = left + width / 12;
        int detail = left + width * 3 / 10;
        int note = left + width * 7 / 10;

        var standings = runs.Standings(level, completed.Players);
        var own = standings.FirstOrDefault(standing => standing.Run.RunnerId == runs.RunnerId);

        canvas.Text($"{(previous ? "Completed" : "Next")}: {level.FullName()}", left, y, Colors.Yellow);
        y += lineHeight * 3 / 2;

        // The next level has no run yet, but keeps the line so the two boards stay level.
        if (previous)
            DrawThisRun(canvas, completed.Result, left, detail, width / 4, y);
        y += lineHeight;

        canvas.Text("Your best", left, y, Colors.Grey);
        canvas.Text(own.Run is null ? "-" : own.Run.Time.ToTimerString(), detail, y, Colors.White);
        if (own.Run is not null)
            canvas.Text($"#{own.Position} of {standings.Count}", detail + width / 4, y, Colors.White);
        y += lineHeight * 3 / 2;

        if (standings.Count == 0)
            canvas.Text("No times yet", left, y, Colors.Grey);

        foreach (var (position, run, submitted) in Leaderboard.Top(standings, Rows, runs.RunnerId))
        {
            uint color = run.RunnerId == runs.RunnerId ? Colors.Yellow : Colors.White;
            canvas.Text($"{position}.", left, y, color);
            canvas.Text(run.Time.ToTimerString(), time, y, color);
            canvas.Text(Shortened(run.RunnerName), detail, y, color);

            if (!submitted)
                canvas.Text("not submitted", note, y, Colors.Grey);
            else if (run.VideoUrl is null)
                canvas.Text("unverified", note, y, Colors.Grey);
            y += lineHeight;
        }
    }

    private static void DrawThisRun(in Canvas canvas, RunResult? result, int left, int time, int column, int y)
    {
        canvas.Text("This run", left, y, Colors.Grey);
        if (result is null)
        {
            canvas.Text("not timed", time, y, Colors.Grey);
            return;
        }

        canvas.Text(result.Run.Time.ToTimerString(), time, y, result.Run.IsValid ? Colors.White : Colors.Red);

        if (!result.Run.IsValid)
            canvas.Text("INVALID", time + column, y, Colors.Red);
        else if (result.PreviousBest is not { } best)
            canvas.Text("first clear", time + column, y, Colors.Green);
        else
            canvas.Text((result.Run.Time - best).ToDifferenceString(), time + column, y,
                result.IsImprovement ? Colors.Green : Colors.Red);
    }

    private static string Shortened(string name) => name.Length <= LongestName ? name : name[..LongestName];
}
