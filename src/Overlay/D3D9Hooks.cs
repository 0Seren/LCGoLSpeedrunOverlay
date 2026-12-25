using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Device = LCGoL.Overlay.Direct3DDevice9FunctionOrdinals;

namespace LCGoL.Overlay;

/// <summary>
/// Draws at EndScene, as the EasyHook version did. The game calls it twice per frame and does not use
/// IDirect3DDevice9.Present.
/// Drawing uses ColorFill on the back buffer, which needs no textures and changes no render state.
/// </summary>
internal static unsafe class D3D9Hooks
{
    // Vtable positions on the other COM objects. Device positions are in Direct3DDevice9FunctionOrdinals.
    private const int Release = 2;              // every COM object
    private const int CreateDevice = 16;        // IDirect3D9
    private const int SurfaceGetDesc = 12;      // IDirect3DSurface9

    private const uint Green = 0xFF00A020;
    private const uint Red = 0xFFC00000;

    private static Detour? _endScene;
    private static Detour? _reset;
    private static volatile bool _enabled;

    private static int _endSceneCount;
    private static readonly Stopwatch _sinceReport = new();

    public static void Install()
    {
        if (_enabled)
            return;

        nint* functions = stackalloc nint[2];
        FindFunctions(functions);

        _endScene = new Detour(functions[0]);
        _reset = new Detour(functions[1]);

        _enabled = true;
        _sinceReport.Restart();
        _endScene.Enable((nint)(delegate* unmanaged[Stdcall]<nint, int>)&EndSceneHook);
        _reset.Enable((nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ResetHook);
        Log.Write("Hooks installed.");
    }

    public static void Remove()
    {
        _enabled = false;
        bool restored = (_endScene?.Disable() ?? true)
                        & (_reset?.Disable() ?? true);
        Log.Write(restored ? "Hooks removed." : "Hooks disabled, but left in place because another hook sits on top.");
    }

    /// <summary>Creates a throwaway device to find the addresses of the functions the game's device uses.</summary>
    private static void FindFunctions(nint* result)
    {
        nint d3d = Native.Direct3DCreate9(32);
        if (d3d == 0)
            throw new InvalidOperationException("Direct3DCreate9 failed");

        // D3DPRESENT_PARAMETERS is 14 32-bit fields.
        uint* parameters = stackalloc uint[14];
        new Span<uint>(parameters, 14).Clear();
        parameters[0] = 1;                                   // BackBufferWidth
        parameters[1] = 1;                                   // BackBufferHeight
        parameters[6] = 1;                                   // SwapEffect = DISCARD
        parameters[7] = (uint)Native.GetDesktopWindow();     // hDeviceWindow
        parameters[8] = 1;                                   // Windowed

        nint device = 0;
        try
        {
            var createDevice = (delegate* unmanaged[Stdcall]<nint, uint, int, nint, uint, uint*, nint*, int>)Method(d3d, CreateDevice);
            int hr = createDevice(d3d, 0, 4 /* NULLREF */, (nint)parameters[7], 0x20 /* software vertex processing */, parameters, &device);
            if (hr < 0)
                throw new InvalidOperationException($"CreateDevice failed: 0x{hr:X8}");

            result[0] = Method(device, (int)Device.EndScene);
            result[1] = Method(device, (int)Device.Reset);
        }
        finally
        {
            ReleaseCom(device);
            ReleaseCom(d3d);
        }
    }

    private static nint Method(nint comObject, int index) => (*(nint**)comObject)[index];

    private static void ReleaseCom(nint comObject)
    {
        if (comObject != 0)
            ((delegate* unmanaged[Stdcall]<nint, uint>)Method(comObject, Release))(comObject);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EndSceneHook(nint device)
    {
        if (_enabled)
        {
            try
            {
                _endSceneCount++;
                Draw(device);
                ReportFrameRate();
            }
            catch (Exception e)
            {
                _enabled = false;
                Log.Write($"Drawing disabled after error: {e}");
            }
        }

        return ((delegate* unmanaged[Stdcall]<nint, int>)_endScene!.Trampoline)(device);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ResetHook(nint device, nint presentParameters)
    {
        int hr = ((delegate* unmanaged[Stdcall]<nint, nint, int>)_reset!.Trampoline)(device, presentParameters);
        Log.Write($"Reset returned 0x{hr:X8}.");
        return hr;
    }

    private static void Draw(nint device)
    {
        nint surface = 0;
        var getBackBuffer = (delegate* unmanaged[Stdcall]<nint, uint, uint, uint, nint*, int>)Method(device, (int)Device.GetBackBuffer);
        if (getBackBuffer(device, 0, 0, 0, &surface) < 0)
            return;

        // D3DSURFACE_DESC is 8 32-bit fields, ending with width and height.
        uint* description = stackalloc uint[8];
        if (((delegate* unmanaged[Stdcall]<nint, uint*, int>)Method(surface, SurfaceGetDesc))(surface, description) >= 0)
        {
            int width = (int)description[6];
            int height = (int)description[7];
            uint color = GameSettings.AreValid() ? Green : Red;

            // The dead space below the HUD, as fractions of the screen.
            Outline(device, surface, 0, (int)(height * 0.921), (int)(width * 0.421), height, color);
            Outline(device, surface, (int)(width * 0.575), (int)(height * 0.916), width, height, color);
        }

        ReleaseCom(surface);
    }

    private static void Outline(nint device, nint surface, int left, int top, int right, int bottom, uint color)
    {
        const int thickness = 3;
        Fill(device, surface, left, top, right, top + thickness, color);
        Fill(device, surface, left, bottom - thickness, right, bottom, color);
        Fill(device, surface, left, top, left + thickness, bottom, color);
        Fill(device, surface, right - thickness, top, right, bottom, color);
    }

    private static void Fill(nint device, nint surface, int left, int top, int right, int bottom, uint color)
    {
        int* rect = stackalloc int[4] { left, top, right, bottom };
        ((delegate* unmanaged[Stdcall]<nint, nint, int*, uint, int>)Method(device, (int)Device.ColorFill))(device, surface, rect, color);
    }

    private static void ReportFrameRate()
    {
        double seconds = _sinceReport.Elapsed.TotalSeconds;
        if (!_enabled || seconds < 5)
            return;

        Log.Write($"EndScene calls per second: {_endSceneCount / seconds:F1} (not FPS). Settings valid: {GameSettings.AreValid()}");
        _endSceneCount = 0;
        _sinceReport.Restart();
    }
}
