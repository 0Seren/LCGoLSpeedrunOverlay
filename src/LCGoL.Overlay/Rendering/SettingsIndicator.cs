using System.Diagnostics;
using LCGoL.Core.Game;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// A spinning rectangle in the bottom right corner: green when the display settings are legal, red when
/// not. It turns with real time, so a cut in a video shows as a jump.
/// </summary>
internal sealed class SettingsIndicator : IWidget
{
    private const double RadiansPerSecond = 4;

    private readonly Stopwatch _running = Stopwatch.StartNew();

    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        float length = canvas.Height / 36f;
        float width = length / 2;
        float centerX = canvas.Width - length;
        float centerY = canvas.Height - length;
        double angle = _running.Elapsed.TotalSeconds * RadiansPerSecond;

        canvas.RotatedRectangle(centerX, centerY, length, width, angle,
            game.HasValidDisplaySettings ? Colors.Green : Colors.Red);
    }
}
