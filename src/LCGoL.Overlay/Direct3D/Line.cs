using System.Runtime.InteropServices;

namespace LCGoL.Overlay.Direct3D;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Point(float X, float Y);

/// <summary>
/// An ID3DXLine. A wide, short line is the simplest way to draw a rectangle at an angle without
/// touching the game's render state. Like <see cref="Font"/>, dispose it before a device reset.
/// </summary>
internal sealed unsafe partial class Line : IDisposable
{
    private const int DrawSlot = 5;
    private const int SetWidthSlot = 11;

    private nint _line;

    [LibraryImport("d3dx9_43")]
    private static partial int D3DXCreateLine(nint device, out nint line);

    public Line(Device9 device)
    {
        int hr = D3DXCreateLine(device.Pointer, out _line);
        if (hr < 0)
            throw new InvalidOperationException($"D3DXCreateLine failed: 0x{hr:X8}");
    }

    /// <summary>Draws to the current render target. Must be called inside a scene.</summary>
    public void Draw(Point from, Point to, float width, uint color)
    {
        ObjectDisposedException.ThrowIf(_line == 0, this);

        ((delegate* unmanaged[Stdcall]<nint, float, int>)Com.Method(_line, SetWidthSlot))(_line, width);
        Point* points = stackalloc Point[] { from, to };
        ((delegate* unmanaged[Stdcall]<nint, Point*, uint, uint, int>)Com.Method(_line, DrawSlot))(_line, points, 2, color);
    }

    public void Dispose()
    {
        Com.Release(_line);
        _line = 0;
    }
}
