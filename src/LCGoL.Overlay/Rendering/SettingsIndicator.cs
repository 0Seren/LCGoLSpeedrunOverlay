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
        float length = ScreenLayout.IndicatorLength(canvas.Height);
        var centre = ScreenLayout.IndicatorCentre(canvas.Width, canvas.Height);
        double angle = _running.Elapsed.TotalSeconds * RadiansPerSecond;

        canvas.RotatedRectangle(centre.X, centre.Y, length, length / 2, angle,
            game.HasValidDisplaySettings ? Colors.Green : Colors.Red);
    }
}
