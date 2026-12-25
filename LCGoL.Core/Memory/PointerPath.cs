using System.Buffers.Binary;

namespace LCGoL.Core.Memory;

/// <summary>
/// Where a value lives: an offset from the start of lcgol.exe, then for each further offset,
/// "follow the 32-bit pointer found there and add this".
/// </summary>
public sealed class PointerPath(int moduleOffset, params int[] offsets)
{
    public bool TryResolve(IMemoryReader memory, out nint address)
    {
        address = memory.ModuleBase + moduleOffset;
        Span<byte> pointer = stackalloc byte[sizeof(uint)];

        foreach (int offset in offsets)
        {
            if (!memory.TryRead(address, pointer))
                return false;

            uint target = BinaryPrimitives.ReadUInt32LittleEndian(pointer);
            if (target == 0)
                return false;

            address = unchecked((nint)(target + (uint)offset));
        }

        return true;
    }
}
