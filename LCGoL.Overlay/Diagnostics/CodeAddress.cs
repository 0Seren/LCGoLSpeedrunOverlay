using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Diagnostics;

/// <summary>
/// Says which program's code an address is in. Asks the kernel and not the module list, because the lock on that
/// list may be held by a thread that is stuck.
/// </summary>
internal static unsafe class CodeAddress
{
    private const uint ImageMemory = 0x1000000;
    private const uint Executable = 0xF0;

    /// <returns>Such as "d3d9.dll+E06A0", or null if the address is not code from a file.</returns>
    public static string? Describe(nint address)
    {
        MemoryInformation memory;
        if (Native.VirtualQuery(address, &memory, sizeof(MemoryInformation)) == 0
            || memory.Type != ImageMemory || (memory.Protect & Executable) == 0)
        {
            return null;
        }

        const int capacity = 512;
        char* path = stackalloc char[capacity];
        int length = Native.K32GetMappedFileNameW(Native.GetCurrentProcess(), address, path, capacity);
        var name = length > 0 ? Path.GetFileName(new string(path, 0, length)) : "unknown";
        return $"{name}+{address - memory.AllocationBase:X}";
    }

    /// <summary>Whether the instruction before this address is a call, so that it may be where one returns to.</summary>
    public static bool FollowsCall(nint address)
    {
        const int length = 7;
        byte* before = stackalloc byte[length];
        if (!Native.TryRead(address - length, new Span<byte>(before, length)))
            return false;

        // call rel32, or call through a register or memory (FF /2) in its various lengths.
        return before[2] == 0xE8 || IsIndirectCall(5) || IsIndirectCall(4) || IsIndirectCall(3) || IsIndirectCall(1) || IsIndirectCall(0);

        bool IsIndirectCall(int at) => before[at] == 0xFF && (before[at + 1] >> 3 & 7) == 2;
    }
}
