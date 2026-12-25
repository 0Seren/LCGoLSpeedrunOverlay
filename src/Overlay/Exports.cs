using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LCGoL.Overlay;

/// <summary>Entry points the launcher runs on a new thread inside the game.</summary>
internal static class Exports
{
    private const nint ApplyProtectionPatch = 1;

    [UnmanagedCallersOnly(EntryPoint = "LCGoL_Start", CallConvs = [typeof(CallConvStdcall)])]
    public static uint Start(nint flags)
    {
        try
        {
            if ((flags & ApplyProtectionPatch) != 0)
                MemoryProtectionPatch.Apply();

            D3D9Hooks.Install();
            return 0;
        }
        catch (Exception e)
        {
            Log.Write($"Start failed: {e}");
            D3D9Hooks.Remove();
            return 1;
        }
    }

    [UnmanagedCallersOnly(EntryPoint = "LCGoL_Stop", CallConvs = [typeof(CallConvStdcall)])]
    public static uint Stop(nint unused)
    {
        try
        {
            D3D9Hooks.Remove();
            return 0;
        }
        catch (Exception e)
        {
            Log.Write($"Stop failed: {e}");
            return 1;
        }
    }
}
