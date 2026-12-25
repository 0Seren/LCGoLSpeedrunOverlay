using System.Runtime.InteropServices;

namespace LCGoL.Overlay.Direct3D;

/// <summary>
/// An ID3DXFont, from the DirectX runtime the game itself installs. It holds video memory, so it must
/// be disposed before the device is reset.
/// </summary>
internal sealed unsafe partial class Font : IDisposable
{
    private const int DrawTextSlot = 15;
    private const uint NoClip = 0x100;

    private nint _font;

    [LibraryImport("d3dx9_43", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int D3DXCreateFontW(nint device, int height, uint width, uint weight, uint mipLevels, int italic,
        uint charSet, uint outputPrecision, uint quality, uint pitchAndFamily, string faceName, out nint font);

    public Font(Device9 device, int height, string faceName = "Arial")
    {
        const uint bold = 700, defaultCharSet = 1, clearTypeNatural = 6;
        int hr = D3DXCreateFontW(device.Pointer, height, 0, bold, 1, 0, defaultCharSet, 0, clearTypeNatural, 0, faceName, out _font);
        if (hr < 0)
            throw new InvalidOperationException($"D3DXCreateFont failed: 0x{hr:X8}");
    }

    /// <summary>Draws to the current render target. Must be called inside a scene.</summary>
    public void Draw(string text, int x, int y, uint color)
    {
        ObjectDisposedException.ThrowIf(_font == 0, this);

        Rectangle area = new(x, y, x, y);
        fixed (char* characters = text)
        {
            ((delegate* unmanaged[Stdcall]<nint, nint, char*, int, Rectangle*, uint, uint, int>)Com.Method(_font, DrawTextSlot))(
                _font, 0, characters, text.Length, &area, NoClip, color);
        }
    }

    public void Dispose()
    {
        Com.Release(_font);
        _font = 0;
    }
}
