using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>What a widget draws on: the back buffer for one frame.</summary>
internal readonly struct Canvas(Device9 device, nint backBuffer, Font font, int width, int height)
{
    public int Width { get; } = width;
    public int Height { get; } = height;

    public void Fill(Rectangle area, uint color) => device.ColorFill(backBuffer, area, color);

    public void Outline(Rectangle area, int thickness, uint color)
    {
        Fill(new(area.Left, area.Top, area.Right, area.Top + thickness), color);
        Fill(new(area.Left, area.Bottom - thickness, area.Right, area.Bottom), color);
        Fill(new(area.Left, area.Top, area.Left + thickness, area.Bottom), color);
        Fill(new(area.Right - thickness, area.Top, area.Right, area.Bottom), color);
    }

    public void Text(string text, int x, int y, uint color) => font.Draw(text, x, y, color);
}
