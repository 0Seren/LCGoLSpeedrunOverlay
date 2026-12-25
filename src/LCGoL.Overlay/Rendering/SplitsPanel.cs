using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;
using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Horizontal splits for a full game run: the last few completed levels, the current one, then the total.
/// Times are compared with the personal best. Nothing is shown until a run starts.
/// </summary>
internal sealed class SplitsPanel(FullRunTimer timer, FullRunRecorder runs) : IWidget
{
    private const int Columns = 4;

    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        if (timer.Status == FullRunStatus.Idle)
            return;

        var area = ScreenLayout.Splits(canvas.Width, canvas.Height);
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int top = area.Top + 8;
        int columnWidth = (area.Right - area.Left) / (Columns + 1);
        bool running = timer.Status == FullRunStatus.Running;

        // While running, one column is the level being played.
        int completedColumns = running ? Columns - 1 : Columns;
        int first = Math.Max(0, timer.Splits.Count - completedColumns);

        int x = area.Left + 10;
        for (int i = first; i < timer.Splits.Count; i++, x += columnWidth)
        {
            var split = timer.Splits[i];
            canvas.Text(split.Level.ShortName(), x, top, Colors.Grey);
            canvas.Text(split.Time.ToTimerString(), x, top + lineHeight, Colors.White);
            DrawDifference(canvas, split.Level, split.Time, x, top + 2 * lineHeight);
        }

        if (running)
            DrawCurrentLevel(canvas, game.Level, x, top, lineHeight);

        DrawTotal(canvas, area.Right - columnWidth, top, lineHeight);
    }

    private void DrawCurrentLevel(in Canvas canvas, GameLevel level, int x, int top, int lineHeight)
    {
        // Between a split and the next level loading, the game still reports the level just completed.
        bool between = timer.HasSplit(level);
        canvas.Text(between ? "Next" : level.ShortName(), x, top, Colors.Yellow);

        // The time to reach, which is where the personal best finished this level.
        if (!between && runs.Comparison?.SplitTime(level) is { } target)
            canvas.Text(target.ToTimerString(), x, top + lineHeight, Colors.Grey);

        // Where the difference goes once the level is completed.
        canvas.Text(timer.CurrentSplitTime.ToTimerString(), x, top + 2 * lineHeight, Colors.White);
    }

    private void DrawTotal(in Canvas canvas, int x, int top, int lineHeight)
    {
        uint color = !timer.IsValid ? Colors.Red
            : timer.Status == FullRunStatus.Finished ? Colors.Green
            : Colors.White;

        canvas.Text(timer.Status == FullRunStatus.Finished ? "Final" : "Run", x, top, Colors.Grey);
        canvas.Text(timer.Time.ToTimerString(), x, top + lineHeight, color);
        if (!timer.IsValid)
            canvas.Text("INVALID", x, top + 2 * lineHeight, Colors.Red);
    }

    private void DrawDifference(in Canvas canvas, GameLevel level, TimeSpan time, int x, int y)
    {
        if (runs.Comparison?.SplitTime(level) is { } target)
        {
            var difference = time - target;
            canvas.Text(difference.ToDifferenceString(), x, y, difference < TimeSpan.Zero ? Colors.Green : Colors.Red);
        }
    }
}
