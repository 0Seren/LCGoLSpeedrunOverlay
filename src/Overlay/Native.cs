using System.Runtime.InteropServices;

namespace LCGoL.Overlay;

internal static unsafe partial class Native
{
    public const uint PageExecuteReadWrite = 0x40;
    public const uint MemCommitReserve = 0x3000;

    [LibraryImport("kernel32")]
    public static partial nint GetModuleHandleW(nint moduleName);

    [LibraryImport("kernel32")]
    public static partial nint GetCurrentProcess();

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool VirtualProtect(nint address, nint size, uint newProtect, out uint oldProtect);

    [LibraryImport("kernel32")]
    public static partial nint VirtualAlloc(nint address, nint size, uint type, uint protect);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool FlushInstructionCache(nint process, nint address, nint size);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ReadProcessMemory(nint process, nint address, void* buffer, nint size, nint* read);

    [LibraryImport("d3d9")]
    public static partial nint Direct3DCreate9(uint sdkVersion);

    [LibraryImport("user32")]
    public static partial nint GetDesktopWindow();

    /// <summary>Reads our own process memory, returning false instead of crashing the game on a bad address.</summary>
    public static bool TryRead<T>(nint address, out T value) where T : unmanaged
    {
        T result = default;
        nint read;
        bool ok = ReadProcessMemory(GetCurrentProcess(), address, &result, sizeof(T), &read) && read == sizeof(T);
        value = result;
        return ok;
    }

    /// <summary>Writes over executable memory. The page stays executable so other threads can keep running it.</summary>
    public static void WriteCode(nint address, ReadOnlySpan<byte> bytes)
    {
        if (!VirtualProtect(address, bytes.Length, PageExecuteReadWrite, out uint old))
            throw new InvalidOperationException($"VirtualProtect failed at 0x{address:X8}");

        bytes.CopyTo(new Span<byte>((void*)address, bytes.Length));
        VirtualProtect(address, bytes.Length, old, out _);
        FlushInstructionCache(GetCurrentProcess(), address, bytes.Length);
    }
}
