namespace LCGoL.Core.Memory;

/// <summary>
/// Where a value lives: an offset from the start of lcgol.exe, then for each further offset,
/// "follow the 32-bit pointer found there and add this".
/// </summary>
public sealed class PointerPath(int moduleOffset, params int[] offsets)
{
    public unsafe bool TryResolve(IMemoryReader memory, out nint address)
    {
        address = memory.ModuleBase + moduleOffset;

        foreach (int offset in offsets)
        {
            uint target;
            if (!memory.TryRead(address, (byte*)&target, sizeof(uint)) || target == 0)
                return false;

            address = unchecked((nint)(target + (uint)offset));
        }

        return true;
    }
}
