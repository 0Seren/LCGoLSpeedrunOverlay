using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Diagnostics;
using LCGoL.Overlay.Hooking;

namespace LCGoL.Overlay;

/// <summary>Entry points the launcher runs on a new thread inside the game.</summary>
internal static class Exports
{
    private static OverlayRuntime? _runtime;

    [UnmanagedCallersOnly(EntryPoint = "LCGoL_Start", CallConvs = [typeof(CallConvStdcall)])]
    public static uint Start(nint unused)
    {
        try
        {
            _runtime = new OverlayRuntime();
            _runtime.Start();
            return 0;
        }
        catch (Exception e)
        {
            Log.Write($"Start failed: {e}");
            DeviceHooks.Remove();
            return 1;
        }
    }

    [UnmanagedCallersOnly(EntryPoint = "LCGoL_Stop", CallConvs = [typeof(CallConvStdcall)])]
    public static uint Stop(nint unused)
    {
        _runtime?.RequestStop();
        return 0;
    }
}
