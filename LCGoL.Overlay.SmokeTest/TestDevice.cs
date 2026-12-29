using System.Diagnostics;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.SmokeTest;

/// <summary>A windowed Direct3D 9 device on a hidden window, rendering the way a game would.</summary>
internal sealed unsafe partial class TestDevice : IDisposable
{
    private const uint Format = 22; // X8R8G8B8

    private readonly int _width;
    private readonly int _height;
    private readonly nint _d3d;
    private readonly nint _device;
    private readonly uint[] _parameters = new uint[14];

    [LibraryImport("d3d9")]
    private static partial nint Direct3DCreate9(uint version);

    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowExW(int extendedStyle, string className, string name, int style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    [LibraryImport("d3dx9_43", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int D3DXSaveSurfaceToFileW(string file, int format, nint surface, nint palette, nint rectangle);

    public TestDevice(int width, int height)
    {
        _width = width;
        _height = height;

        nint window = CreateWindowExW(0, "STATIC", "smoke test", 0, 0, 0, width, height, 0, 0, 0, 0);
        _parameters[0] = (uint)width;
        _parameters[1] = (uint)height;
        _parameters[2] = Format;
        _parameters[3] = 1;            // back buffer count
        _parameters[6] = 3;            // SwapEffect = COPY, so the back buffer can be read after Present
        _parameters[7] = (uint)window;
        _parameters[8] = 1;            // windowed

        _d3d = Direct3DCreate9(32);
        nint device = 0;
        fixed (uint* parameters = _parameters)
        {
            var create = (delegate* unmanaged[Stdcall]<nint, uint, int, nint, uint, uint*, nint*, int>)Method(_d3d, 16);
            Marshal.ThrowExceptionForHR(create(_d3d, 0, 1, window, 0x40, parameters, &device));
        }

        _device = device;
    }

    /// <summary>The address of one of the device's functions.</summary>
    public nint Function(int slot) => Method(_device, slot);

    /// <summary>
    /// Puts another function in the device's table, as some programs do to hook it. Direct3D makes the table anew when a
    /// state block is used, as the overlay's text does.
    /// </summary>
    public void SetFunction(int slot, nint function)
    {
        nint* entry = *(nint**)_device + slot;
        Native.VirtualProtect((nint)entry, sizeof(nint), Native.PageExecuteReadWrite, out uint old);
        *entry = function;
        Native.VirtualProtect((nint)entry, sizeof(nint), old, out _);
    }

    /// <summary>A small surface in video memory, which a reset fails for as long as it exists.</summary>
    public nint CreateRenderTarget()
    {
        nint surface = 0;
        ((delegate* unmanaged[Stdcall]<nint, int, int, uint, uint, uint, int, nint*, nint, int>)Method(_device, 28))(
            _device, 64, 64, Format, 0, 0, 0, &surface, 0);
        return surface;
    }

    public void RunFrames(TimeSpan duration)
    {
        var elapsed = Stopwatch.StartNew();
        do
        {
            ((delegate* unmanaged[Stdcall]<nint, uint, nint, uint, uint, float, uint, int>)Method(_device, 43))(_device, 0, 0, 1, 0xFF000000, 1, 0);
            ((delegate* unmanaged[Stdcall]<nint, int>)Method(_device, 41))(_device); // BeginScene
            ((delegate* unmanaged[Stdcall]<nint, int>)Method(_device, 42))(_device); // EndScene
            ((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int>)Method(_device, 17))(_device, 0, 0, 0, 0);
            Thread.Sleep(16);
        }
        while (elapsed.Elapsed < duration);
    }

    public bool Reset()
    {
        fixed (uint* parameters = _parameters)
        {
            int hr = ((delegate* unmanaged[Stdcall]<nint, uint*, int>)Method(_device, 16))(_device, parameters);
            if (hr < 0)
                Console.WriteLine($"      Reset returned 0x{hr:X8}");
            return hr >= 0;
        }
    }

    public uint Pixel(int x, int y)
    {
        nint backBuffer = BackBuffer();
        nint copy = 0;
        ((delegate* unmanaged[Stdcall]<nint, int, int, uint, uint, nint*, nint, int>)Method(_device, 36))(_device, _width, _height, Format, 2, &copy, 0);
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, int>)Method(_device, 32))(_device, backBuffer, copy);

        // D3DLOCKED_RECT: pitch, then the address of the pixels.
        nint* locked = stackalloc nint[2];
        ((delegate* unmanaged[Stdcall]<nint, nint*, nint, uint, int>)Method(copy, 13))(copy, locked, 0, 0x10);
        uint value = *(uint*)(locked[1] + y * locked[0] + x * sizeof(uint));
        ((delegate* unmanaged[Stdcall]<nint, int>)Method(copy, 14))(copy);

        Release(copy);
        Release(backBuffer);
        return value;
    }

    public void SaveBackBuffer(string path)
    {
        nint backBuffer = BackBuffer();
        Marshal.ThrowExceptionForHR(D3DXSaveSurfaceToFileW(path, 3 /* PNG */, backBuffer, 0, 0));
        Release(backBuffer);
    }

    public void Dispose()
    {
        Release(_device);
        Release(_d3d);
    }

    private nint BackBuffer()
    {
        nint surface = 0;
        ((delegate* unmanaged[Stdcall]<nint, uint, uint, uint, nint*, int>)Method(_device, 18))(_device, 0, 0, 0, &surface);
        return surface;
    }

    private static nint Method(nint comObject, int slot) => (*(nint**)comObject)[slot];

    public static void Release(nint comObject) => ((delegate* unmanaged[Stdcall]<nint, uint>)Method(comObject, 2))(comObject);
}
