using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Diagnostics;
using LCGoL.Overlay.Direct3D;
using Slot = LCGoL.Overlay.Direct3D.Direct3DDevice9FunctionOrdinals;

namespace LCGoL.Overlay.Hooking;

/// <summary>
/// Hooks EndScene and Reset on the game's device and forwards them to a listener. Static because
/// native code can only call static methods. The game has been seen calling EndScene twice per frame.
/// </summary>
internal static unsafe partial class DeviceHooks
{
    private static Detour? _endScene;
    private static Detour? _reset;
    private static IDeviceListener? _listener;

    public static void Install(IDeviceListener listener)
    {
        var (endScene, reset) = FindFunctions();
        _endScene = new Detour(endScene);
        _reset = new Detour(reset);

        // The listener must be in place before the first hooked call can arrive.
        _listener = listener;
        _endScene.Enable((nint)(delegate* unmanaged[Stdcall]<nint, int>)&EndSceneHook);
        _reset.Enable((nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ResetHook);
        Log.Write("Hooks installed.");
    }

    /// <summary>
    /// Stops forwarding and restores the game's functions. A function that another overlay has hooked
    /// since stays hooked, and only passes calls through.
    /// </summary>
    public static void Remove()
    {
        _listener = null;
        bool restored = (_endScene?.Disable() ?? true) & (_reset?.Disable() ?? true);
        Log.Write(restored ? "Hooks removed." : "Hooks disabled, but left in place because another hook sits on top.");
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EndSceneHook(nint device)
    {
        var listener = _listener;
        try
        {
            listener?.OnEndScene(new Device9(device));
        }
        catch (Exception e)
        {
            // An exception escaping into native code would close the game.
            listener?.OnError(e);
        }

        return ((delegate* unmanaged[Stdcall]<nint, int>)_endScene!.Trampoline)(device);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ResetHook(nint device, nint presentParameters)
    {
        var listener = _listener;
        try
        {
            listener?.OnBeforeReset();
        }
        catch (Exception e)
        {
            listener?.OnError(e);
        }

        // The game gets the real result: it retries a reset that fails while it is in the background.
        int hr = ((delegate* unmanaged[Stdcall]<nint, nint, int>)_reset!.Trampoline)(device, presentParameters);
        // A removed overlay that is still passing calls through stays quiet.
        if (listener is not null)
            Log.Write($"Reset returned 0x{hr:X8}.");

        return hr;
    }
}
