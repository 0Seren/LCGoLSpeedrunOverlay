using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Hooking;

namespace LCGoL.Overlay.SmokeTest;

/// <summary>
/// Stands between the overlay and Direct3D, as another program's hooks do, to do on request what a real game
/// meets when it is tabbed out of. Install it before the overlay, so that the overlay hooks on top.
/// </summary>
internal static unsafe class FakeDriver
{
    private const int DeviceLost = unchecked((int)0x88760868);

    private static Detour? _present;
    private static Detour? _reset;

    /// <summary>Frames are not shown, as another program has the screen.</summary>
    public static bool ScreenIsLost { get; set; }

    /// <summary>Showing a frame never returns, as when the graphics hang during play.</summary>
    public static bool PresentIsStuck { get; set; }

    /// <summary>A reset never returns, as when the screen froze.</summary>
    public static bool ResetIsStuck { get; set; }

    public static void Install(TestDevice device)
    {
        _present = new Detour(device.Function(17));
        _present.Enable((nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int>)&Present);
        _reset = new Detour(device.Function(16));
        _reset.Enable((nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&Reset);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Present(nint device, nint source, nint destination, nint window, nint region)
    {
        if (PresentIsStuck)
            Thread.Sleep(Timeout.Infinite);

        return ScreenIsLost
            ? DeviceLost
            : ((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int>)_present!.Trampoline)(device, source, destination, window, region);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Reset(nint device, nint parameters)
    {
        if (ResetIsStuck)
            Thread.Sleep(Timeout.Infinite);

        return ((delegate* unmanaged[Stdcall]<nint, nint, int>)_reset!.Trampoline)(device, parameters);
    }
}
