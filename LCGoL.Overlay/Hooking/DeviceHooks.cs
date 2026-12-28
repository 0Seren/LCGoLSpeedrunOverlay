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
    private static Detour? _devicePresent;
    private static Detour? _swapChainPresent;
    private static bool _seenDevice;
    private static bool _resetChanged;

    [ThreadStatic]
    private static int _presenting; // One Present may call the other; a frame must be seen once.
    private static IDeviceListener? _listener;

    public static void Install(IDeviceListener listener)
    {
        var (endScene, reset) = FindFunctions();
        // Present is hooked later, from the game's device, and again after every install.
        _devicePresent = _swapChainPresent = null;
        _seenDevice = _resetChanged = false;

        // The listener must be in place before the first hooked call can arrive, and Reset must be hooked before
        // anything is drawn: a reset fails unless we have released our video memory first.
        _listener = listener;
        HookReset(reset);
        Hook(ref _endScene, endScene, (nint)(delegate* unmanaged[Stdcall]<nint, int>)&EndSceneHook);
        Log.Write("Hooks installed.");
    }

    private static void HookReset(nint function) =>
        Hook(ref _reset, function, (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ResetHook);

    /// <exception cref="InvalidOperationException">The function could not be hooked.</exception>
    private static void Hook(ref Detour? hook, nint function, nint replacement)
    {
        // Another program may be hooking the same function right now. If so, start again on top of its hook.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            hook = new Detour(function);
            if (hook.Enable(replacement))
                return;
        }

        throw new InvalidOperationException($"The function at 0x{function:X8} could not be hooked.");
    }

    /// <summary>
    /// Stops forwarding and restores the game's functions. A function that another overlay has hooked
    /// since stays hooked, and only passes calls through.
    /// </summary>
    public static void Remove()
    {
        _listener = null;
        bool restored = (_endScene?.Disable() ?? true) & (_reset?.Disable() ?? true)
                        & (_devicePresent?.Disable() ?? true) & (_swapChainPresent?.Disable() ?? true);
        Log.Write(restored ? "Hooks removed." : "Hooks disabled, but left in place because another hook sits on top.");
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EndSceneHook(nint device)
    {
        var listener = _listener;
        try
        {
            if (listener is not null)
            {
                if (!_seenDevice)
                {
                    _seenDevice = true;
                    CheckResetOf(new Device9(device));
                    HookPresent(new Device9(device));
                }

                WatchReset();
                listener.OnEndScene(new Device9(device));
            }
        }
        catch (Exception e)
        {
            // An exception escaping into native code would close the game.
            listener?.OnError(e);
        }

        return ((delegate* unmanaged[Stdcall]<nint, int>)_endScene!.Trampoline)(device);
    }

    /// <summary>Makes sure that the function we hooked is the one the game's own device uses.</summary>
    private static void CheckResetOf(Device9 device)
    {
        nint reset = Com.Method(device.Pointer, (int)Slot.Reset);
        if (reset == _reset!.Target)
            return;

        Log.Write($"The game's device has another Reset, 0x{reset:X8} and not 0x{_reset.Target:X8}. Hooking that one.");
        if (!_reset.Disable())
            throw new InvalidOperationException("The Reset hook could not be moved.");

        HookReset(reset);
    }

    /// <summary>
    /// Notices another program changing Reset after us, without which a failing reset could not be explained. If it
    /// put back the original function, our hook is put in again.
    /// </summary>
    private static void WatchReset()
    {
        if (_resetChanged || _reset!.IsInPlace)
            return;

        _resetChanged = true;
        Log.Write(_reset.Reinstate()
            ? "Another program had removed our Reset hook. It is back."
            : "Another program has hooked Reset on top of ours. That is fine if it passes calls on.");
    }

    // The addresses come from the game's own device: the throwaway one has no swap chain.
    private static void HookPresent(Device9 device)
    {
        try
        {
            if (!device.TryGetSwapChain(out nint swapChain))
                throw new InvalidOperationException("GetSwapChain failed");

            nint swapChainPresent = Com.Method(swapChain, 3);
            Com.Release(swapChain);

            Hook(ref _devicePresent, Com.Method(device.Pointer, (int)Slot.Present),
                (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int>)&DevicePresentHook);
            Hook(ref _swapChainPresent, swapChainPresent,
                (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, uint, int>)&SwapChainPresentHook);
        }
        catch (Exception e)
        {
            Log.Write($"Recording is not available: {e.Message}");
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DevicePresentHook(nint device, nint source, nint destination, nint window, nint region)
    {
        Presenting();
        try
        {
            return ((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int>)_devicePresent!.Trampoline)(
                device, source, destination, window, region);
        }
        finally
        {
            _presenting--;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SwapChainPresentHook(
        nint swapChain, nint source, nint destination, nint window, nint region, uint flags)
    {
        Presenting();
        try
        {
            return ((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, uint, int>)_swapChainPresent!.Trampoline)(
                swapChain, source, destination, window, region, flags);
        }
        finally
        {
            _presenting--;
        }
    }

    private static void Presenting()
    {
        if (_presenting++ > 0)
            return;

        var listener = _listener;
        try
        {
            listener?.OnPresent();
        }
        catch (Exception e)
        {
            listener?.OnError(e);
        }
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
