using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Hooking;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.SmokeTest;

/// <summary>
/// Behaves as Steam's overlay does: hooks the Reset the device has at the start, holds video memory, and lets go of it
/// only when that hook is called. If it is not, every reset fails.
/// </summary>
internal static unsafe partial class OtherOverlay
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
    private static nint _wrapper;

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

    /// <summary>
    /// Puts a function of another program in the device's table, which calls the one that was there. It is machine code, to
    /// start as a compiled function does and to be able to go away.
    /// </summary>
    public static void Wrap(TestDevice device)
    {
        _wrapped = device.Function(16);
        _wrapper = Native.VirtualAlloc(0, 4096, Native.MemCommitReserve, Native.PageExecuteReadWrite);
        ReadOnlySpan<byte> code =
        [
            0x55, 0x8B, 0xEC,       // push ebp; mov ebp, esp
            0x83, 0xEC, 0x08,       // sub esp, 8
            0xFF, 0x75, 0x0C,       // push [parameters]
            0xFF, 0x75, 0x08,       // push [device]
            0xB8, 0, 0, 0, 0,       // mov eax, the wrapped function
            0xFF, 0xD0,             // call eax
            0xC9, 0xC2, 0x08, 0x00, // leave; ret 8
        ];
        code.CopyTo(new Span<byte>((void*)_wrapper, code.Length));
        *(nint*)(_wrapper + 13) = _wrapped;
        device.SetFunction(16, _wrapper);
    }

    /// <summary>Takes that function away again, and its memory with it.</summary>
    public static void Unload(TestDevice device)
    {
        if (device.Function(16) == _wrapper)
            device.SetFunction(16, _wrapped);

        VirtualFree(_wrapper, 0, 0x8000 /* release */);
    }

    [LibraryImport("kernel32")]
    private static partial int VirtualFree(nint address, nint size, uint type);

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
