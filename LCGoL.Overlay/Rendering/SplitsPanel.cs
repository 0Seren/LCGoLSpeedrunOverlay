using LCGoL.Core.Display;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Timing;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Horizontal splits for a full game run: the splits around the one being played, then the total. Always
/// shown, so before a run it lists what is coming and the times to beat.
/// </summary>
internal sealed class SplitsPanel(Func<RunView> currentRun, Func<bool> ilMode) : IWidget
{
    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        var run = currentRun();
        var area = ScreenLayout.Splits(canvas.Width, canvas.Height);
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int top = area.Top + 8;
        int columnWidth = (area.Right - area.Left) / (RunView.Columns + 1);

        int x = area.Left + 10;
        for (int i = 0; i < run.Rows.Count; i++)
        {
            if (i < run.Completed)
                DrawCompleted(canvas, run.Rows[i], x, top, lineHeight);
            else
                DrawUpcoming(canvas, run, run.Rows[i], i == run.Completed && run.Status == FullRunStatus.Running, x, top, lineHeight);
            x += columnWidth;
        }

        DrawTotal(canvas, run, area.Right - columnWidth, top, lineHeight);
    }

    private static void DrawCompleted(in Canvas canvas, in RunRow row, int x, int top, int lineHeight)
    {
        canvas.Text(row.Name, x, top, Colors.Grey);
        canvas.Text(row.Time?.ToTimerString() ?? "-", x, top + lineHeight, Colors.White);

        if (row.Time - row.Target is { } difference)
        {
            canvas.Text(difference.ToDifferenceString(), x, top + 2 * lineHeight,
                difference < TimeSpan.Zero ? Colors.Green : Colors.Red);
        }
    }

    private static void DrawUpcoming(in Canvas canvas, RunView run, in RunRow row, bool current, int x, int top, int lineHeight)
    {
        canvas.Text(row.Name, x, top, current ? Colors.Yellow : Colors.Grey);

        // The time to reach, which is where the run compared with finished this split.
        if (row.Target is { } target)
            canvas.Text(target.ToTimerString(), x, top + lineHeight, Colors.Grey);

        // Where the difference goes once the split is completed.
        if (current)
            canvas.Text(run.CurrentSplitTime.ToTimerString(), x, top + 2 * lineHeight, Colors.White);
    }

    private void DrawTotal(in Canvas canvas, RunView run, int x, int top, int lineHeight)
    {
        // Said here so that nobody sets off on a full run with it on.
        if (run.Status == FullRunStatus.Idle && ilMode())
        {
            canvas.Text("Run", x, top, Colors.Grey);
            canvas.Text("off (IL mode)", x, top + lineHeight, Colors.Yellow);
            return;
        }

        bool finished = run.Status == FullRunStatus.Finished;
        uint color = !run.IsValid ? Colors.Red : finished ? Colors.Green : Colors.White;

        canvas.Text(finished ? "Final" : "Run", x, top, Colors.Grey);
        canvas.Text(run.Time.ToTimerString(), x, top + lineHeight, color);
        if (!run.IsValid)
            canvas.Text("INVALID", x, top + 2 * lineHeight, Colors.Red);
    }
}
