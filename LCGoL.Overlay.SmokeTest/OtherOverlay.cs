using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Hooking;

namespace LCGoL.Overlay.SmokeTest;

/// <summary>
/// Behaves as Steam's overlay does: hooks the Reset the device has at the start, holds video memory, and lets go of it
/// only when that hook is called. If it is not, every reset fails.
/// </summary>
internal static unsafe class OtherOverlay
{
    private static Detour? _reset;
    private static nint _videoMemory;

    public static int ResetsSeen { get; private set; }

    public static void Install(TestDevice device)
    {
        _reset = new Detour(device.Function(16));
        _reset.Enable((nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&Reset);
        _videoMemory = device.CreateRenderTarget();
        _create = device.CreateRenderTarget;
    }

    private static Func<nint>? _create;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Reset(nint device, nint parameters)
    {
        ResetsSeen++;
        TestDevice.Release(_videoMemory);
        _videoMemory = 0;
        int result = ((delegate* unmanaged[Stdcall]<nint, nint, int>)_reset!.Trampoline)(device, parameters);
        if (result >= 0)
            _videoMemory = _create!();

        return result;
    }
}
