using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Horizontal splits for a full game run: the levels around the one being played, then the total. Times
/// are compared with the personal best. Shown from the moment a new game starts loading.
/// </summary>
internal sealed class SplitsPanel(FullRunTimer timer, FullRunRecorder runs) : IWidget
{
    private const int Columns = 4;
    private const int CompletedShown = 2; // while there are enough levels still to come
    private const int LevelCount = (int)GameLevel.XolotlsStronghold + 1;

    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        // Before the run starts, what is coming is shown. The timer still holds the last run's values then.
        bool waiting = timer.Status == FullRunStatus.Idle;
        if (waiting && (state == GameState.InMainMenu || !RunRules.IsAtFirstLevelStart(game)))
            return;

        var area = ScreenLayout.Splits(canvas.Width, canvas.Height);
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int top = area.Top + 8;
        int columnWidth = (area.Right - area.Left) / (Columns + 1);
        var best = waiting
            ? runs.PersonalBest(game.PlayerCount > 1 ? PlayerMode.Coop : PlayerMode.Solo)
            : runs.Comparison;

        DrawLevels(canvas, best, waiting ? 0 : timer.Splits.Count, area.Left + 10, top, columnWidth, lineHeight);
        DrawTotal(canvas, waiting, area.Right - columnWidth, top, lineHeight);
    }

    private void DrawLevels(in Canvas canvas, FullRunRecord? best, int completed, int x, int top, int columnWidth, int lineHeight)
    {
        int first = Math.Clamp(completed - CompletedShown, 0, LevelCount - Columns);
        var upcoming = GameLevel.TempleOfLight;

        for (int column = 0; column < first + Columns; column++)
        {
            bool done = column < completed;
            GameLevel level;
            if (done)
            {
                level = timer.Splits[column].Level;
            }
            else
            {
                // The levels without a split, in the order the game plays them.
                while (completed > 0 && timer.HasSplit(upcoming))
                    upcoming++;
                level = upcoming++;
            }

            if (column < first)
                continue;

            if (done)
                DrawCompleted(canvas, best, timer.Splits[column], x, top, lineHeight);
            else
                DrawUpcoming(canvas, best, level, column == completed && timer.Status == FullRunStatus.Running, x, top, lineHeight);
            x += columnWidth;
        }
    }

    private static void DrawCompleted(in Canvas canvas, FullRunRecord? best, Split split, int x, int top, int lineHeight)
    {
        canvas.Text(split.Level.ShortName(), x, top, Colors.Grey);
        canvas.Text(split.Time.ToTimerString(), x, top + lineHeight, Colors.White);

        if (best?.SplitTime(split.Level) is { } target)
        {
            var difference = split.Time - target;
            canvas.Text(difference.ToDifferenceString(), x, top + 2 * lineHeight,
                difference < TimeSpan.Zero ? Colors.Green : Colors.Red);
        }
    }

    private void DrawUpcoming(in Canvas canvas, FullRunRecord? best, GameLevel level, bool current, int x, int top, int lineHeight)
    {
        canvas.Text(level.ShortName(), x, top, current ? Colors.Yellow : Colors.Grey);

        // The time to reach, which is where the personal best finished this level.
        if (best?.SplitTime(level) is { } target)
            canvas.Text(target.ToTimerString(), x, top + lineHeight, Colors.Grey);

        // Where the difference goes once the level is completed.
        if (current)
            canvas.Text(timer.CurrentSplitTime.ToTimerString(), x, top + 2 * lineHeight, Colors.White);
    }

    private void DrawTotal(in Canvas canvas, bool waiting, int x, int top, int lineHeight)
    {
        bool finished = timer.Status == FullRunStatus.Finished;
        bool invalid = !waiting && !timer.IsValid;
        uint color = invalid ? Colors.Red : finished ? Colors.Green : Colors.White;

        canvas.Text(finished ? "Final" : "Run", x, top, Colors.Grey);
        canvas.Text((waiting ? TimeSpan.Zero : timer.Time).ToTimerString(), x, top + lineHeight, color);
        if (invalid)
            canvas.Text("INVALID", x, top + 2 * lineHeight, Colors.Red);
    }
}
