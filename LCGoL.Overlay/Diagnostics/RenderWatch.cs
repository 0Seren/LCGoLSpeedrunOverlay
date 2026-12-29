using System.Runtime.InteropServices;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Diagnostics;

/// <summary>
/// Watches the game's render thread from another one. The screen has been seen to freeze for good in a device reset
/// as the game was tabbed back into, with OBS and Steam hooked in too, and shortly after one. This writes down whose code
/// the game's threads are stuck in, and in the end closes the game in the hope that this gives the screen back.
/// </summary>
internal sealed unsafe class RenderWatch : IDisposable
{
    // A reset takes about a second. These count the seconds this thread has seen, not the clock, so that a PC
    // that was asleep is not taken for a stuck one.
    private const int FirstReport = 5;
    private const int SecondReport = 15;
    private const int GiveUp = 30;

    /// <summary>With no frames for this long the game is most likely tabbed out of. Noted for comparison.</summary>
    private const int NoFrames = 10;

    private readonly ManualResetEvent _stop = new(false);
    private volatile int _renderThread;
    private volatile int _activity;
    private volatile bool _inReset;
    private volatile bool _lost;
    private volatile string _stage = "";

    public RenderWatch()
    {
        ThreadStack.Prepare();
        new Thread(Run) { IsBackground = true, Name = "LCGoL render watch" }.Start();
    }

    /// <summary>The render thread is alive. Called on every frame.</summary>
    public void Frame()
    {
        _renderThread = Native.GetCurrentThreadId();
        _activity++;
    }

    /// <summary>While the game does not have the screen, it is normal that it draws nothing.</summary>
    public void ScreenIsLost(bool lost) => _lost = lost;

    /// <param name="stage">What the reset is doing now, for the log.</param>
    public void InReset(string stage)
    {
        Frame();
        _stage = stage;
        _inReset = true;
    }

    public void ResetDone()
    {
        _inReset = false;
        Frame();
    }

    private void Run()
    {
        int seen = 0, seconds = 0;
        while (!_stop.WaitOne(1000))
        {
            int activity = _activity;
            if (activity != seen || _renderThread == 0)
            {
                seen = activity;
                seconds = 0;
                continue;
            }

            seconds++;
            if (!_inReset && _lost)
            {
                if (seconds == NoFrames)
                    Report($"No frame for {seconds} s, as the game is tabbed out of.");
            }
            else if (!_inReset)
            {
                if (seconds == NoFrames)
                {
                    Report($"No frame for {seconds} s, although the game has the screen.");
                    ReportOtherThreads();
                }
                else if (seconds >= GiveUp && IsInGraphics(ThreadStack.Describe(_renderThread)))
                {
                    CloseGame($"The game has been stuck for {GiveUp} s.");
                }
            }
            else if (seconds is FirstReport or SecondReport)
            {
                Report($"The reset has been stuck for {seconds} s, {_stage}.");
                if (seconds == SecondReport)
                    ReportOtherThreads();
            }
            else if (seconds >= GiveUp)
            {
                CloseGame($"The reset has been stuck for {GiveUp} s, {_stage}.");
            }
        }
    }

    /// <summary>
    /// Whether a thread is in Direct3D, the graphics driver or one of our hooks, and so held up by graphics. A game that is
    /// busy with something else, such as reading files, is left alone.
    /// </summary>
    private static bool IsInGraphics(string stack) =>
        stack.Contains("d3d9.dll", StringComparison.OrdinalIgnoreCase)
        || stack.Contains("nvd3dum", StringComparison.OrdinalIgnoreCase)
        || stack.Contains("LCGoL.Overlay.dll", StringComparison.OrdinalIgnoreCase);

    // If the render thread is waiting for a lock, one of these has it.
    private void ReportOtherThreads()
    {
        using var game = System.Diagnostics.Process.GetCurrentProcess();
        int self = Native.GetCurrentThreadId();
        foreach (System.Diagnostics.ProcessThread thread in game.Threads)
        {
            if (thread.Id == self || thread.Id == _renderThread)
                continue;

            var stack = ThreadStack.Describe(thread.Id);
            if (IsInGraphics(stack))
                Log.Write($"  Thread {thread.Id} is in: {stack}");
        }
    }

    private void Report(string what) => Log.Write($"{what} The game's render thread is in: {ThreadStack.Describe(_renderThread)}");

    private void CloseGame(string why)
    {
        // On a thread of its own, because the log may be what is stuck, and the game must close all the same.
        var logging = new Thread(() =>
        {
            Report(why);
            Log.Write("Closing the game, to give the screen back.");
        }) { IsBackground = true };
        logging.Start();
        logging.Join(2000);
        Native.TerminateProcess(Native.GetCurrentProcess(), 1);
    }

    public void Dispose() => _stop.Set();
}

/// <summary>Reads what another thread of this process is doing, by stopping it for a moment.</summary>
internal static unsafe class ThreadStack
{
    private const int StackSize = 16 * 1024;
    private const int PageSize = 4096;
    private const int MostFrames = 40;

    // The 32-bit CONTEXT structure.
    private const int ContextSize = 716;
    private const uint ControlAndInteger = 0x10003;
    private const int EipOffset = 0xB8, EspOffset = 0xC4;

    private const uint SuspendAndRead = 0x0002 | 0x0008;

    /// <summary>
    /// Has Windows look up the functions used while a thread is stopped. Looking them up takes a lock, which the
    /// stopped thread could be holding.
    /// </summary>
    public static void Prepare()
    {
        uint nothing;
        Native.SuspendThread(0);
        Native.GetThreadContext(0, null);
        Native.ReadStopped(0, 0, &nothing, 0, null);
        Native.ResumeThread(0);
    }

    public static string Describe(int threadId)
    {
        nint thread = Native.OpenThread(SuspendAndRead, 0, threadId);
        if (thread == 0)
            return "unknown";

        var context = (byte*)NativeMemory.AlignedAlloc(ContextSize, 16);
        var stack = (byte*)NativeMemory.AllocZeroed(StackSize);
        try
        {
            NativeMemory.Clear(context, ContextSize);
            *(uint*)context = ControlAndInteger;
            nint process = Native.GetCurrentProcess();

            // Nothing in here may allocate, log or take a lock: the stopped thread could be holding it.
            bool read = false;
            if (Native.SuspendThread(thread) != uint.MaxValue)
            {
                read = Native.GetThreadContext(thread, context) != 0;
                nint top = *(nint*)(context + EspOffset);
                for (int at = 0; read && at < StackSize; at += PageSize)
                {
                    if (Native.ReadStopped(process, top + at, stack + at, PageSize, null) == 0)
                        break; // The end of the stack.
                }

                Native.ResumeThread(thread);
            }

            return read ? Describe(*(nint*)(context + EipOffset), new ReadOnlySpan<nint>(stack, StackSize / sizeof(nint))) : "unknown";
        }
        finally
        {
            NativeMemory.Free(stack);
            NativeMemory.AlignedFree(context);
            Native.CloseHandle(thread);
        }
    }

    // Everything on the stack that looks like the return from a call. Some may be left over from earlier calls.
    private static string Describe(nint current, ReadOnlySpan<nint> stack)
    {
        var frames = new List<string> { CodeAddress.Describe(current) ?? $"{current:X}" };
        foreach (nint value in stack)
        {
            if (frames.Count == MostFrames)
                break;

            if (CodeAddress.Describe(value) is { } place && CodeAddress.FollowsCall(value))
                frames.Add(place);
        }

        return string.Join(" < ", frames);
    }
}
