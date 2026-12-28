using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// The level (IL) time and the best for that level, always visible left of Lara's portrait.
/// </summary>
internal sealed class LevelTimePanel(LevelTimer level, RunRecorder runs) : IWidget
{
    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        var area = ScreenLayout.LevelTime(canvas.Width, canvas.Height);
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int label = area.Left + 10;
        int value = label + 2 * lineHeight;
        int top = area.Top + 8;

        DrawLevel(canvas, label, value, top);
        DrawPersonalBest(canvas, label, value, top + lineHeight, game);
    }

    private void DrawLevel(in Canvas canvas, int label, int value, int y)
    {
        canvas.Text("IL", label, y, Colors.Grey);

        if (level.Status == LevelTimerStatus.Idle)
        {
            canvas.Text("-", value, y, Colors.Grey);
            return;
        }

        // A finished attempt is compared with what the best was before it.
        var result = level.Status == LevelTimerStatus.Finished ? runs.LastResult : null;
        var difference = result is null ? null : result.Run.Time - result.PreviousBest;

        uint color = !level.IsValid || difference > TimeSpan.Zero ? Colors.Red
            : result is null ? Colors.White
            : Colors.Green;
        canvas.Text(level.Time.ToTimerString(), value, y, color);

        if (difference is { } change)
            canvas.Text(change.ToDifferenceString(), value + canvas.Width / 20, y,
                result!.IsImprovement ? Colors.Green : Colors.Red);
    }

    private void DrawPersonalBest(in Canvas canvas, int label, int value, int y, in GameSnapshot game)
    {
        canvas.Text("PB", label, y, Colors.Grey);

        if (level.Status == LevelTimerStatus.Finished && runs.LastResult is { } result)
        {
            if (result.PreviousBest is { } previous)
                canvas.Text(previous.ToTimerString(), value, y, Colors.Blue);
            else
                canvas.Text("first clear", value, y, Colors.White);

            return;
        }

        var best = level.Status == LevelTimerStatus.Running
            ? runs.PersonalBest(level.Level, level.Players)
            : runs.PersonalBest(game.Level, game.PlayerCount);
        canvas.Text(best?.ToTimerString() ?? "-", value, y, Colors.Blue);
    }
}
