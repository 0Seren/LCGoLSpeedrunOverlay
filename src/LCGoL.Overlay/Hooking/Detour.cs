using System.Buffers.Binary;

using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Hooking;

/// <summary>
/// A 5 byte x86 jump hook. It moves the first instructions of a function into a trampoline, or follows
/// the jump that another overlay (such as Steam's) has already written there.
/// </summary>
internal sealed unsafe class Detour
{
    private const int JumpLength = 5;
    private const int TrampolineSize = 32;

    private readonly nint _target;
    private long _original;
    private long _patched;

    /// <summary>Call this to run the function as it was before the hook.</summary>
    public nint Trampoline { get; }

    public Detour(nint target)
    {
        _target = target;
        var head = new ReadOnlySpan<byte>((void*)target, 16);

        Trampoline = Native.VirtualAlloc(0, TrampolineSize, Native.MemCommitReserve, Native.PageExecuteReadWrite);
        if (Trampoline == 0)
            throw new InvalidOperationException("VirtualAlloc failed");

        var code = new Span<byte>((void*)Trampoline, TrampolineSize);
        if (head[0] == 0xE9)
        {
            nint existing = target + JumpLength + BinaryPrimitives.ReadInt32LittleEndian(head[1..]);
            WriteJump(code, Trampoline, existing);
            return;
        }

        int length = 0;
        while (length < JumpLength)
        {
            int instruction = PrologueInstructionLength(head[length..]);
            if (instruction == 0)
                throw new InvalidOperationException($"Unrecognised function start at 0x{target:X8}: {Convert.ToHexString(head)}");

            length += instruction;
        }

        head[..length].CopyTo(code);
        WriteJump(code[length..], Trampoline + length, target + length);
    }

    /// <summary>
    /// Length of the instructions that open Windows functions. All of them behave the same wherever they
    /// are placed. Returns 0 for anything else, which must not be moved without being understood.
    /// </summary>
    private static int PrologueInstructionLength(ReadOnlySpan<byte> code) => code switch
    {
        [>= 0x50 and <= 0x57, ..] => 1,      // push register
        [0x6A, ..] => 2,                     // push imm8
        [0x68, ..] => 5,                     // push imm32
        [>= 0xB8 and <= 0xBF, ..] => 5,      // mov register, imm32
        [0x8B, >= 0xC0, ..] => 2,            // mov register, register
        [0x83, 0xEC, ..] => 3,               // sub esp, imm8
        [0x81, 0xEC, ..] => 6,               // sub esp, imm32
        _ => 0,
    };

    public void Enable(nint replacement)
    {
        _original = *(long*)_target;
        long patched = _original;
        WriteJump(new Span<byte>(&patched, JumpLength), _target, replacement);
        _patched = patched;
        Swap(_original, _patched);
    }

    /// <summary>Restores the original bytes, unless something else has hooked over ours since.</summary>
    public bool Disable() => _patched == 0 || Swap(_patched, _original);

    private bool Swap(long expected, long value)
    {
        if (!Native.VirtualProtect(_target, sizeof(long), Native.PageExecuteReadWrite, out uint old))
            return false;

        // One 8 byte exchange, so a thread never sees a half written jump.
        bool swapped = Interlocked.CompareExchange(ref *(long*)_target, value, expected) == expected;
        Native.VirtualProtect(_target, sizeof(long), old, out _);
        Native.FlushInstructionCache(Native.GetCurrentProcess(), _target, sizeof(long));
        return swapped;
    }

    private static void WriteJump(Span<byte> destination, nint from, nint to)
    {
        destination[0] = 0xE9;
        BinaryPrimitives.WriteInt32LittleEndian(destination[1..], unchecked((int)(to - (from + JumpLength))));
    }
}
