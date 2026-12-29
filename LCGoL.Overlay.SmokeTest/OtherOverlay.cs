using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Hooking;
using LCGoL.Overlay.Interop;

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
    private static nint _wrapped;

    /// <summary>The start of the device's Reset, to put back later with <see cref="PutBack"/>.</summary>
    public static (nint Function, long Start) Remember(TestDevice device) => (device.Function(16), *(long*)device.Function(16));

    /// <summary>Removes any hook that came since, as a program does that thinks it is removing its own.</summary>
    public static void PutBack((nint Function, long Start) saved)
    {
        Native.VirtualProtect(saved.Function, sizeof(long), Native.PageExecuteReadWrite, out uint old);
        *(long*)saved.Function = saved.Start;
        Native.VirtualProtect(saved.Function, sizeof(long), old, out _);
        Native.FlushInstructionCache(Native.GetCurrentProcess(), saved.Function, sizeof(long));
    }

    /// <summary>Puts a function of our own in the device's table, which calls the one that was there.</summary>
    public static void Wrap(TestDevice device)
    {
        _wrapped = device.Function(16);
        device.SetFunction(16, (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&Wrapper);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Wrapper(nint device, nint parameters) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, int>)_wrapped)(device, parameters);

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
