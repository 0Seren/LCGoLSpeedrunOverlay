using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;

namespace LCGoL.Overlay.Rendering;

/// <summary>Shows what the overlay reads from the game, in the bottom left dead space.</summary>
internal sealed class StatusPanel(LevelTimer timer, RunRecorder runs) : IWidget
{
    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        var area = ScreenLayout.BottomLeft(canvas.Width, canvas.Height);
        uint settingsColor = game.HasValidDisplaySettings ? Colors.Green : Colors.Red;

        canvas.Fill(area, Colors.PanelBackground);
        canvas.Outline(area, 2, settingsColor);

        int lineHeight = canvas.Height / 55;
        int left = area.Left + 10;
        int middle = area.Left + (area.Right - area.Left) / 2;
        int top = area.Top + 6;

        canvas.Text($"Level: {game.Level}", left, top, Colors.White);
        canvas.Text($"Area: {game.AreaCode}", left, top + lineHeight, Colors.White);
        canvas.Text($"State: {state}", left, top + 2 * lineHeight, Colors.White);

        DrawLevelTimer(canvas, left, top + 3 * lineHeight);
        DrawPersonalBest(canvas, middle, top + 3 * lineHeight, game);

        canvas.Text($"Game time: {game.GameTime.ToTimerString()}", middle, top, Colors.White);
        canvas.Text($"Players: {game.PlayerCount}", middle, top + lineHeight, Colors.White);
        canvas.Text(game.HasValidDisplaySettings ? "VSync 60Hz: OK" : "VSync 60Hz: INVALID", middle, top + 2 * lineHeight, settingsColor);
    }

    private void DrawPersonalBest(in Canvas canvas, int x, int y, in GameSnapshot game)
    {
        // A finished attempt is compared with what the best was before it.
        if (timer.Status == LevelTimerStatus.Finished && runs.LastResult is { } result)
        {
            if (result.PreviousBest is not { } previous)
            {
                canvas.Text("Best: first completion", x, y, Colors.White);
                return;
            }

            var difference = result.Run.Time - previous;
            string sign = difference < TimeSpan.Zero ? "-" : "+";
            canvas.Text($"Best: {previous.ToTimerString()} ({sign}{difference.Duration().ToTimerString()})", x, y,
                result.IsImprovement ? Colors.Green : Colors.Red);
            return;
        }

        var best = timer.Status == LevelTimerStatus.Running
            ? runs.PersonalBest(timer.Level, timer.Players)
            : runs.PersonalBest(game.Level, game.PlayerCount);
        canvas.Text($"Best: {best?.ToTimerString() ?? "-"}", x, y, Colors.White);
    }

    private void DrawLevelTimer(in Canvas canvas, int x, int y)
    {
        if (timer.Status == LevelTimerStatus.Idle)
        {
            canvas.Text("IL time: -", x, y, Colors.White);
            return;
        }

        uint color = !timer.IsValid ? Colors.Red
            : timer.Status == LevelTimerStatus.Finished ? Colors.Green
            : Colors.White;
        canvas.Text($"IL time: {timer.Time.ToTimerString()}", x, y, color);
    }
}
