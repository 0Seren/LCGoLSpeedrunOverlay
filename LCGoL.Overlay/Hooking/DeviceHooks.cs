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
    private static Detour? _newReset; // Direct3D's own, if the device started with another.
    private static Detour? _devicePresent;
    private static Detour? _swapChainPresent;
    private static bool _seenDevice;
    private static bool _resetChanged, _newResetChanged;
    private static RenderWatch? _watch;
    private static nint _deviceReset; // The Reset the game's device had when we last looked.
    private static nint _notFollowed; // One that was left alone, and said so once.

    [ThreadStatic]
    private static int _resetting; // One Reset may call the other; a reset must be handled once.

    [ThreadStatic]
    private static int _presenting; // One Present may call the other; a frame must be seen once.
    private static IDeviceListener? _listener;

    public static void Install(IDeviceListener listener)
    {
        var (endScene, reset) = FindFunctions();
        // Present is hooked later, from the game's device, and again after every install.
        _devicePresent = _swapChainPresent = null;
        _newReset = null;
        _seenDevice = _resetChanged = _newResetChanged = false;
        _deviceReset = _notFollowed = 0;

        // The listener must be in place before the first hooked call can arrive, and Reset must be hooked before
        // anything is drawn: a reset fails unless we have released our video memory first.
        _listener = listener;
        _watch?.Dispose();
        _watch = new RenderWatch();
        Hook(ref _reset, reset, _resetHook);
        Hook(ref _endScene, endScene, (nint)(delegate* unmanaged[Stdcall]<nint, int>)&EndSceneHook);
        Log.Write("Hooks installed.");
    }

    private static readonly nint _resetHook = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ResetHook;
    private static readonly nint _newResetHook = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&NewResetHook;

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
        bool restored = (_endScene?.Disable() ?? true) & (_reset?.Disable() ?? true) & (_newReset?.Disable() ?? true)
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
                WatchReset(ref _reset, ref _resetChanged, _resetHook);
                WatchReset(ref _newReset, ref _newResetChanged, _newResetHook);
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
    /// Makes sure that we hear of a reset when the device's Reset is no longer the function we hooked.
    /// </summary>
    /// <remarks>
    /// The first time Windows runs a program (and again after the PC was reset with it open) the device gets a stand-in
    /// from apphelp.dll. That goes once anything uses a Direct3D state block, which rebuilds the device's function table.
    /// Steam's overlay has hooked the stand-in by then. If it is not told of a reset it keeps its video memory, every
    /// reset fails, and the game makes a new device over and over.
    /// </remarks>
    private static void FollowReset(Device9 device)
    {
        nint reset = Com.Method(device.Pointer, (int)Slot.Reset);
        if (reset == _deviceReset)
            return;

        _deviceReset = reset;
        if (reset == _reset!.Target || reset == _newReset?.Target || reset == _notFollowed)
            return;

        // Direct3D has only the one. A second would be new to us, and there is no third hook for it.
        if (_newReset is not null && IsDirect3D(CodeAddress.Describe(reset)))
        {
            _notFollowed = reset;
            Log.Write($"The device's Reset has changed again, to {CodeAddress.Describe(reset)}. It is not followed.");
            return;
        }

        var (from, to) = (CodeAddress.Describe(_reset.Target), CodeAddress.Describe(reset));

        // Another program's function is left alone: it calls the one that was there, which leads to a hook of ours. Hooking it
        // would mean giving up one that is needed, and its memory may go away with the program.
        if (!IsDirect3D(to))
        {
            _notFollowed = reset;
            Log.Write($"The device's Reset has changed to {to ?? "code that is in no file"}. That is fine if it passes calls on.");
            return;
        }

        try
        {
            Hook(ref _newReset, reset, _newResetHook);
            Log.Write($"The device's Reset has changed from {from} to {to}. Both are hooked, and resets go through the first as well.");
        }
        catch (InvalidOperationException e)
        {
            _newReset = null;
            Log.Write($"The device's Reset has changed from {from} to {to}, which cannot be hooked: {e.Message}");
        }
    }

    private static bool IsDirect3D(string? place) => place?.StartsWith("d3d9.dll", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>
    /// Notices another program changing Reset after us, without which a failing reset could not be explained. If our
    /// hook is gone, it is put in again.
    /// </summary>
    private static void WatchReset(ref Detour? hook, ref bool changed, nint replacement)
    {
        if (changed || hook is null || hook.IsInPlace)
            return;

        changed = true;
        if (hook.Reinstate())
        {
            Log.Write("Another program had removed our Reset hook. It is back.");
        }
        else if (Detour.IsHooked(hook.Target))
        {
            Log.Write($"Another program has hooked Reset on top of ours: {Detour.Destination(hook.Target)}. " +
                      "That is fine if it passes calls on.");
        }
        else if (!Detour.Exists(hook.Target))
        {
            Log.Write("The Reset we hooked has gone, with the program it belonged to.");
        }
        else
        {
            // One that was there before us took its hook away, and ours with it.
            Hook(ref hook, hook.Target, replacement);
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
            {
                _watch?.ScreenIsLost(true);
                listener?.OnDeviceLost();
            }
            else if (result >= 0)
            {
                _watch?.ScreenIsLost(false);
                listener?.OnScreenBack();
            }
        }
        catch (Exception e)
        {
            listener?.OnError(e);
        }

        return result;
    }

    // The function the device had at the start.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ResetHook(nint device, nint presentParameters)
    {
        nint next = _reset!.Trampoline;
        return _resetting > 0 ? Call(next, device, presentParameters) : ResetDevice(next, device, presentParameters);
    }

    // Direct3D's own, when the device started with a stand-in. Whoever hooked the stand-in must hear of this too, so the
    // call goes there first, and the stand-in leads back here.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int NewResetHook(nint device, nint presentParameters)
    {
        nint next = _newReset!.Trampoline;
        if (_resetting > 0)
            return Call(next, device, presentParameters);

        // It may have been another program's, and gone with it.
        bool standInExists = Detour.Exists(_reset!.Target);
        return ResetDevice(standInExists ? _reset.Target : next, device, presentParameters);
    }

    private static int Call(nint reset, nint device, nint presentParameters) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, int>)reset)(device, presentParameters);

    // Each step is logged as it is taken. If the screen freezes, the log is all that is left to say how far it came.
    private static int ResetDevice(nint next, nint device, nint presentParameters)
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
        int hr;
        _resetting++;
        try
        {
            hr = Call(next, device, presentParameters);
        }
        finally
        {
            _resetting--;
        }

        if (listener is null)
            return hr;

        watch?.ResetDone();
        Log.Write($"Reset returned 0x{hr:X8}.");
        try
        {
            if (hr >= 0)
            {
                watch?.ScreenIsLost(false);
                listener.OnScreenBack();
            }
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
