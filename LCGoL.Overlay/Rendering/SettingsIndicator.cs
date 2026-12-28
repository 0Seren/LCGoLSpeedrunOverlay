using System.Diagnostics;
using LCGoL.Core.Game;
using LCGoL.Core.Settings;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// A spinning rectangle in the bottom right corner: green when the settings are legal for a run, red when
/// not. It cannot be hidden. It turns with real time, so a cut in a video shows as a jump.
/// </summary>
internal sealed class SettingsIndicator(Func<OverlaySettings> settings) : IWidget
{
    private const double RadiansPerSecond = 4;

    private readonly Stopwatch _running = Stopwatch.StartNew();

    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        float length = ScreenLayout.IndicatorLength(canvas.Height);
        var centre = ScreenLayout.IndicatorCentre(canvas.Width, canvas.Height);
        double angle = _running.Elapsed.TotalSeconds * RadiansPerSecond;

        canvas.RotatedRectangle(centre.X, centre.Y, length, length / 2, angle,
            game.HasValidDisplaySettings && !settings().ShowDebug ? Colors.Green : Colors.Red);
    }
}
