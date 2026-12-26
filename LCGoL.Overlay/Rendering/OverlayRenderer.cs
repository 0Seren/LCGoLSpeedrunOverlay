using LCGoL.Core.Game;
using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>Draws the widgets onto the back buffer and owns the video memory they need.</summary>
internal sealed class OverlayRenderer(params IWidget[] widgets) : IDisposable
{
    private Font? _font;
    private Font? _heading;
    private Line? _line;

    public void Draw(Device9 device, GameState state, in GameSnapshot game)
    {
        if (!device.TryGetBackBuffer(out nint backBuffer))
            return;

        try
        {
            if (Surface9.TryGetSize(backBuffer, out int width, out int height))
                DrawOnto(device, backBuffer, width, height, state, game);
        }
        finally
        {
            // Holding a back buffer reference would make the game's next Reset fail.
            Com.Release(backBuffer);
        }
    }

    private void DrawOnto(Device9 device, nint backBuffer, int width, int height, GameState state, in GameSnapshot game)
    {
        _font ??= new Font(device, height / 60);
        _heading ??= new Font(device, height / 36);
        _line ??= new Line(device);

        // Text goes to the current render target, which may not be the back buffer. Switch, then restore.
        if (!device.TryGetRenderTarget(out nint previousTarget))
            return;

        var previousViewport = device.GetViewport();
        try
        {
            if (!device.SetRenderTarget(backBuffer))
                return;

            var canvas = new Canvas(device, backBuffer, _font, _heading, _line, width, height);
            foreach (var widget in widgets)
                widget.Draw(canvas, state, game);
        }
        finally
        {
            device.SetRenderTarget(previousTarget);
            device.SetViewport(previousViewport);
            Com.Release(previousTarget);
        }
    }

    /// <summary>Releases video memory. It is recreated on the next draw.</summary>
    public void Dispose()
    {
        _font?.Dispose();
        _font = null;
        _heading?.Dispose();
        _heading = null;
        _line?.Dispose();
        _line = null;
    }
}
