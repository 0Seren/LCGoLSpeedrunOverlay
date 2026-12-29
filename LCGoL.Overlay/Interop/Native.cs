using System.Runtime.InteropServices;

namespace LCGoL.Overlay.Interop;

/// <summary>MEMORY_BASIC_INFORMATION in a 32-bit process.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MemoryInformation
{
    public nint BaseAddress;
    public nint AllocationBase;
    public uint AllocationProtect;
    public nint RegionSize;
    public uint State;
    public uint Protect;
    public uint Type;
}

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
    private static partial bool ReadProcessMemory(nint process, nint address, byte* buffer, nint size, nint* read);

    [LibraryImport("user32")]
    public static partial nint GetDesktopWindow();

    [LibraryImport("kernel32")]
    public static partial int GetCurrentThreadId();

    [LibraryImport("kernel32")]
    public static partial nint VirtualQuery(nint address, MemoryInformation* information, nint size);

    [LibraryImport("kernel32")]
    public static partial int K32GetMappedFileNameW(nint process, nint address, char* name, int capacity);

    [LibraryImport("kernel32")]
    public static partial nint OpenThread(uint access, int inherit, int threadId);

    [LibraryImport("kernel32")]
    public static partial int CloseHandle(nint handle);

    [LibraryImport("kernel32")]
    public static partial int GetThreadContext(nint thread, byte* context);

    /// <summary>Reads our own process memory, returning false instead of crashing the game on a bad address.</summary>
    public static bool TryRead(nint address, Span<byte> buffer)
    {
        fixed (byte* destination = buffer)
        {
            nint read;
            return ReadProcessMemory(GetCurrentProcess(), address, destination, buffer.Length, &read) && read == buffer.Length;
        }
    }
}
