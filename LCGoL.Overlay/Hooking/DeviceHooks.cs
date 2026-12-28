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
    private static RenderWatch? _watch;
    private static nint _deviceReset; // The Reset the game's device had when we last looked.

    [ThreadStatic]
    private static int _presenting; // One Present may call the other; a frame must be seen once.
    private static IDeviceListener? _listener;

    public static void Install(IDeviceListener listener)
    {
        var (endScene, reset) = FindFunctions();
        // Present is hooked later, from the game's device, and again after every install.
        _devicePresent = _swapChainPresent = null;
        _seenDevice = _resetChanged = false;
        _deviceReset = 0;

        // The listener must be in place before the first hooked call can arrive, and Reset must be hooked before
        // anything is drawn: a reset fails unless we have released our video memory first.
        _listener = listener;
        _watch?.Dispose();
        _watch = new RenderWatch();
        HookReset(reset);
        Hook(ref _endScene, endScene, (nint)(delegate* unmanaged[Stdcall]<nint, int>)&EndSceneHook);
        Log.Write("Hooks installed.");
    }

    private static void HookReset(nint function) => HookReset(ref _reset, function);

    private static void HookReset(ref Detour? hook, nint function) =>
        Hook(ref hook, function, (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ResetHook);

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
        _watch?.Dispose();
        _watch = null;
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
                _watch?.Frame();
                if (!_seenDevice)
                {
                    _seenDevice = true;
                    HookPresent(new Device9(device));
                }

                FollowReset(new Device9(device));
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

    /// <summary>
    /// Makes sure that the function we hooked is the one the game's own device uses. That can change: the first time
    /// a program runs, Windows gives its device a Reset from apphelp.dll, and takes it away after the first frame.
    /// </summary>
    private static void FollowReset(Device9 device)
    {
        nint reset = Com.Method(device.Pointer, (int)Slot.Reset);
        if (reset == _deviceReset)
            return;

        _deviceReset = reset;
        if (reset == _reset!.Target)
            return;

        // It may be another program's wrapper round the function we hooked. Our hook works then, so it is only
        // given up once the other one is in place.
        Log.Write($"The game's device has another Reset, 0x{reset:X8} and not 0x{_reset.Target:X8}. Hooking that one.");
        Detour? moved = null;
        try
        {
            HookReset(ref moved, reset);
        }
        catch (InvalidOperationException e)
        {
            Log.Write($"Keeping the first Reset hook: {e.Message}");
            return;
        }

        if (_reset.Disable())
        {
            _reset = moved;
            return;
        }

        // With both in place, the hook would call itself for ever.
        moved!.Disable();
        Log.Write("Keeping the first Reset hook, because another hook sits on top of it.");
    }

    /// <summary>
    /// Notices another program changing Reset after us, without which a failing reset could not be explained. If our
    /// hook is gone, it is put in again.
    /// </summary>
    private static void WatchReset()
    {
        if (_resetChanged || _reset!.IsInPlace)
            return;

        _resetChanged = true;
        if (_reset.Reinstate())
        {
            Log.Write("Another program had removed our Reset hook. It is back.");
        }
        else if (Detour.IsHooked(_reset.Target))
        {
            Log.Write($"Another program has hooked Reset on top of ours: {Detour.Destination(_reset.Target)}. " +
                      "That is fine if it passes calls on.");
        }
        else
        {
            // One that was there before us took its hook away, and ours with it.
            HookReset(_reset.Target);
            Log.Write("Another program had removed its Reset hook and ours. Ours is back.");
        }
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
            return Presented(((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int>)_devicePresent!.Trampoline)(
                device, source, destination, window, region));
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
            return Presented(((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, uint, int>)_swapChainPresent!.Trampoline)(
                swapChain, source, destination, window, region, flags));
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

    /// <summary>Showing a frame is where the game learns that it has lost the screen, and so do we.</summary>
    private static int Presented(int result)
    {
        var listener = _listener;
        try
        {
            if (Direct3DException.IsLost(result))
                listener?.OnDeviceLost();
        }
        catch (Exception e)
        {
            listener?.OnError(e);
        }

        return result;
    }

    // Each step is logged as it is taken. If the screen freezes, the log is all that is left to say how far it came.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ResetHook(nint device, nint presentParameters)
    {
        // A removed overlay that is still passing calls through stays quiet.
        var listener = _listener;
        var watch = _watch;
        if (listener is not null)
        {
            watch?.InReset("in our own code");
            Log.Write($"Reset to {Describe((uint*)presentParameters)}.");
        }

        try
        {
            listener?.OnBeforeReset();
        }
        catch (Exception e)
        {
            listener?.OnError(e);
        }

        if (listener is not null)
        {
            Log.Write("Reset: our part is done, passing it on.");
            watch?.InReset("after our part was done");
        }

        // The game gets the real result: it retries a reset that fails while it is in the background.
        int hr = ((delegate* unmanaged[Stdcall]<nint, nint, int>)_reset!.Trampoline)(device, presentParameters);
        if (listener is null)
            return hr;

        watch?.ResetDone();
        Log.Write($"Reset returned 0x{hr:X8}.");
        try
        {
            if (hr >= 0)
                listener.OnAfterReset();
        }
        catch (Exception e)
        {
            listener.OnError(e);
        }

        return hr;
    }

    // D3DPRESENT_PARAMETERS is 14 32-bit fields.
    private static string Describe(uint* parameters) => parameters == null ? "nothing"
        : $"{parameters[0]}x{parameters[1]}, {(parameters[8] != 0 ? "windowed" : $"full screen at {parameters[12]} Hz")}, interval {parameters[13]}";
}
