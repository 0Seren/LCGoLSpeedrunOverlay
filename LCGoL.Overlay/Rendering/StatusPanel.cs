using LCGoL.Core.Formatting;
using LCGoL.Core.Game;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Shows what the overlay reads from the game, in the bottom right dead space. Runs do not count while
/// it is shown.
/// </summary>
internal sealed class StatusPanel : IWidget
{
    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        var area = ScreenLayout.Debug(canvas.Width, canvas.Height);
        uint settingsColor = game.HasValidDisplaySettings ? Colors.Green : Colors.Red;

        canvas.Fill(area, Colors.PanelBackground);
        canvas.Outline(area, 2, settingsColor);

        int lineHeight = canvas.Height / 55;
        int left = area.Left + 10;
        int middle = area.Left + (area.Right - area.Left) / 2;
        int top = area.Top + 6;

        canvas.Text("Runs do not count while this panel is shown (F8)", left, top + 3 * lineHeight, Colors.Red);

        canvas.Text($"Level: {game.Level}", left, top, Colors.White);
        canvas.Text($"Area: {game.AreaCode}", left, top + lineHeight, Colors.White);
        canvas.Text($"State: {state}", left, top + 2 * lineHeight, Colors.White);

        canvas.Text($"Game time: {game.GameTime.ToTimerString()}", middle, top, Colors.White);
        canvas.Text($"Players: {game.PlayerCount}", middle, top + lineHeight, Colors.White);
        canvas.Text(game.HasValidDisplaySettings ? "VSync 60Hz: OK" : "VSync 60Hz: INVALID", middle, top + 2 * lineHeight, settingsColor);
    }}
