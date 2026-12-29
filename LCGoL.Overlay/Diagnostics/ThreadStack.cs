using System.Runtime.InteropServices;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Diagnostics;

/// <summary>
/// Reads what another thread of this process is doing, without stopping it. That is exact for a thread that waits, which
/// is what this is for. One that is running may give a jumble. Stopping it instead could hang the whole process, if it
/// was collecting garbage or held a lock.
/// </summary>
internal sealed unsafe class ThreadStack : IDisposable
{
    private const int StackSize = 16 * 1024;
    private const int PageSize = 4096;
    private const int MostFrames = 40;

    // The 32-bit CONTEXT structure.
    private const int ContextSize = 716;
    private const uint ControlAndInteger = 0x10003;
    private const int EipOffset = 0xB8, EspOffset = 0xC4;

    private const uint ReadContext = 0x0008;

    private readonly byte* _context = (byte*)NativeMemory.AlignedAlloc(ContextSize, 16);
    private readonly byte* _stack = (byte*)NativeMemory.AllocZeroed(StackSize);

    /// <summary>
    /// Where the thread is, then what looks like the return address of each call that led there. Some may be left over
    /// from earlier calls. Empty if the thread cannot be read.
    /// </summary>
    public IReadOnlyList<string> Read(int threadId)
    {
        nint thread = Native.OpenThread(ReadContext, 0, threadId);
        if (thread == 0)
            return [];

        try
        {
            NativeMemory.Clear(_context, ContextSize);
            NativeMemory.Clear(_stack, StackSize);
            *(uint*)_context = ControlAndInteger;
            if (Native.GetThreadContext(thread, _context) == 0)
                return [];
        }
        finally
        {
            Native.CloseHandle(thread);
        }

        nint top = *(nint*)(_context + EspOffset);
        for (int at = 0; at < StackSize; at += PageSize)
        {
            if (!Native.TryRead(top + at, new Span<byte>(_stack + at, PageSize)))
                break; // The end of the stack.
        }

        nint current = *(nint*)(_context + EipOffset);
        var frames = new List<string> { CodeAddress.Describe(current) ?? $"{current:X}" };
        foreach (nint value in new ReadOnlySpan<nint>(_stack, StackSize / sizeof(nint)))
        {
            if (frames.Count == MostFrames)
                break;

            if (CodeAddress.Describe(value) is { } place && CodeAddress.FollowsCall(value))
                frames.Add(place);
        }

        return frames;
    }

    public void Dispose()
    {
        NativeMemory.AlignedFree(_context);
        NativeMemory.Free(_stack);
    }
}
