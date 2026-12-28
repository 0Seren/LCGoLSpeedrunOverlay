using System.Runtime.InteropServices;
using LCGoL.Overlay.Direct3D;
using LCGoL.Overlay.Interop;
using Slot = LCGoL.Overlay.Direct3D.Direct3DDevice9FunctionOrdinals;

namespace LCGoL.Overlay.Hooking;

internal static unsafe partial class DeviceHooks
{
    private const int CreateDeviceSlot = 16; // IDirect3D9

    [LibraryImport("d3d9")]
    private static partial nint Direct3DCreate9(uint sdkVersion);

    /// <summary>Creates a throwaway device to find the addresses of the functions the game's device uses.</summary>
    private static (nint EndScene, nint Reset) FindFunctions()
    {
        nint d3d = Direct3DCreate9(32);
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
            var createDevice = (delegate* unmanaged[Stdcall]<nint, uint, int, nint, uint, uint*, nint*, int>)Com.Method(d3d, CreateDeviceSlot);
            int hr = createDevice(d3d, 0, 4 /* NULLREF */, (nint)parameters[7], 0x20 /* software vertex processing */, parameters, &device);
            if (hr < 0)
                throw new InvalidOperationException($"CreateDevice failed: 0x{hr:X8}");

            return (Com.Method(device, (int)Slot.EndScene), Com.Method(device, (int)Slot.Reset));
        }
        finally
        {
            Com.Release(device);
            Com.Release(d3d);
        }
    }
}
