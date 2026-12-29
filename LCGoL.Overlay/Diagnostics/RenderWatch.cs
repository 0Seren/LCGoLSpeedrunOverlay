using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Diagnostics;

/// <summary>
/// Notices the game's render thread being stuck. The screen has been seen to freeze for good in a device reset as the
/// game was tabbed back into, with OBS and Steam hooked in too, and shortly after one. This writes down whose code the
/// game's threads are stuck in, and in the end closes the game in the hope that this gives the screen back.
/// </summary>
/// <remarks>
/// There are two threads. The watch only counts, and must never wait for anything that the stuck thread could be holding:
/// the log, the heap, or the lock Windows takes to load a DLL or start a thread. All that is left to the reporter. If
/// the reporter gets stuck as well, the watch closes the game without it.
/// </remarks>
internal sealed unsafe class RenderWatch : IDisposable
{
    // A reset takes about a second. These count the seconds this thread has seen, not the clock, so that a PC
    // that was asleep is not taken for a stuck one.
    private const int FirstReport = 5;
    private const int SecondReport = 15;
    private const int GiveUp = 30;

    /// <summary>
    /// Outside a reset, when the reporter does not answer and so cannot say whether the game is stuck or busy. It being
    /// stuck as well speaks for the first, but a disk that does not respond would do that too.
    /// </summary>
    private const int GiveUpUnanswered = 60;

    /// <summary>With no frames for this long the game is tabbed out of, or stuck.</summary>
    private const int NoFrames = 10;

    /// <summary>
    /// Outside a reset the game may just be busy, so for the last seconds before giving up it has to be found in the same
    /// place in graphics code every time.
    /// </summary>
    private const int SamplesNeeded = 10;
    private const int FramesCompared = 8;

    private enum Task
    {
        Report,
        ReportWithOthers,
        Sample,
        Closing,
    }

    /// <param name="Activity">Which wait this is about.</param>
    private sealed record Request(Task Task, string What, int Activity);

    private readonly ManualResetEvent _stop = new(false);
    private readonly AutoResetEvent _asked = new(false);
    private readonly ManualResetEvent _closingLogged = new(false);
    private readonly ConcurrentQueue<Request> _requests = new();
    private readonly nint _terminateProcess = NativeLibrary.GetExport(NativeLibrary.Load("kernel32.dll"), "TerminateProcess");

    private volatile int _renderThread;
    private volatile int _activity;
    private volatile bool _inReset;
    private volatile bool _lost;
    private volatile string _stage = "";
    private volatile int _waiting; // Requests the reporter has not dealt with yet.
    private volatile int _samplesInSamePlace;
    private volatile int _sampledActivity; // Which wait those are from. An earlier one says nothing about this.
    private int _silentFor; // Seconds in a row that there were some. For the watch only.

    public RenderWatch()
    {
        // Both start now, as a thread cannot be started while another holds the lock for loading DLLs.
        new Thread(Watch) { IsBackground = true, Name = "LCGoL render watch" }.Start();
        new Thread(Report) { IsBackground = true, Name = "LCGoL render watch reports" }.Start();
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

    private void Watch()
    {
        int seen = 0, seconds = 0;
        while (!_stop.WaitOne(1000))
        {
            try
            {
                int activity = _activity;
                if (activity != seen || _renderThread == 0)
                {
                    seen = activity;
                    seconds = 0;
                    continue;
                }

                Judge(++seconds, activity);
            }
            catch (Exception)
            {
                // There is nobody to tell, and an exception that gets out of here would close the game.
            }
        }
    }

    private void Judge(int seconds, int activity)
    {
        _silentFor = _waiting > 0 ? _silentFor + 1 : 0;
        if (_inReset)
        {
            var what = $"The reset has been stuck for {seconds} s, {_stage}.";
            if (seconds == FirstReport)
                Ask(Task.Report, what, activity);
            else if (seconds == SecondReport)
                Ask(Task.ReportWithOthers, what, activity);
            else if (seconds >= GiveUp)
                CloseGame(what, activity);
        }
        else if (_lost)
        {
            if (seconds == NoFrames)
                Ask(Task.Report, $"No frame for {seconds} s, as the game is tabbed out of.", activity);
        }
        else
        {
            if (seconds == NoFrames)
                Ask(Task.ReportWithOthers, $"No frame for {seconds} s, although the game has the screen.", activity);
            else if ((seconds >= GiveUp && _sampledActivity == activity && _samplesInSamePlace >= SamplesNeeded)
                     || (seconds >= GiveUpUnanswered && _silentFor >= SamplesNeeded))
                CloseGame($"The game has been stuck for {seconds} s.", activity);
            else if (seconds > GiveUp - 2 * SamplesNeeded && _waiting == 0)
                Ask(Task.Sample, "", activity); // Never two at once: taken together, they would say nothing about time.
        }
    }

    private void Ask(Task task, string what, int activity)
    {
        Interlocked.Increment(ref _waiting);
        _requests.Enqueue(new Request(task, what, activity));
        _asked.Set();
    }

    private void CloseGame(string why, int activity)
    {
        Ask(Task.Closing, why, activity);
        _closingLogged.WaitOne(2000);
        ((delegate* unmanaged[Stdcall]<nint, uint, int>)_terminateProcess)(-1 /* this process */, 1);
    }

    private void Report()
    {
        using var stacks = new ThreadStack();
        WarmUp(stacks);
        var place = "";
        while (WaitHandle.WaitAny([_stop, _asked]) != 0)
        {
            while (_requests.TryDequeue(out var request))
            {
                try
                {
                    if (request.Task == Task.Sample)
                    {
                        // Counts how often in a row the thread is in the same place, during one and the same wait.
                        var frames = stacks.Read(_renderThread);
                        var now = string.Join(" < ", frames.Take(FramesCompared));
                        bool same = now == place && request.Activity == _sampledActivity && frames.Any(IsGraphics);
                        _samplesInSamePlace = same ? _samplesInSamePlace + 1 : 0;
                        _sampledActivity = request.Activity; // After the count, so that an old one is never taken for new.
                        place = now;
                    }
                    else
                    {
                        Describe(request, stacks);
                    }
                }
                catch (Exception e)
                {
                    Log.Write($"The render watch could not report: {e.Message}");
                }

                Interlocked.Decrement(ref _waiting);
            }
        }
    }

    // Has Windows look up everything used here while no thread is stuck, as that takes the lock for loading DLLs.
    private static void WarmUp(ThreadStack stacks)
    {
        try
        {
            stacks.Read(Native.GetCurrentThreadId());
            using var game = Process.GetCurrentProcess();
            _ = game.Threads.Count;
        }
        catch (Exception e)
        {
            Log.Write($"The render watch may not be able to report: {e.Message}");
        }
    }

    private void Describe(Request request, ThreadStack stacks)
    {
        Log.Write($"{request.What} The game's render thread is in: {string.Join(" < ", stacks.Read(_renderThread))}");
        if (request.Task == Task.Closing)
        {
            Log.Write("Closing the game, to give the screen back.");
            _closingLogged.Set();
        }

        if (request.Task != Task.ReportWithOthers)
            return;

        // If the render thread is waiting for a lock, one of these has it.
        using var game = Process.GetCurrentProcess();
        int self = Native.GetCurrentThreadId();
        foreach (ProcessThread thread in game.Threads)
        {
            if (thread.Id == self || thread.Id == _renderThread)
                continue;

            var frames = stacks.Read(thread.Id);
            if (frames.Any(IsGraphics))
                Log.Write($"  Thread {thread.Id} is in: {string.Join(" < ", frames)}");
        }
    }

    /// <summary>Whether code is Direct3D's, the graphics driver's or one of our hooks.</summary>
    private static bool IsGraphics(string place) =>
        place.StartsWith("d3d9.dll", StringComparison.OrdinalIgnoreCase)
        || place.StartsWith("nvd3dum", StringComparison.OrdinalIgnoreCase)
        || place.StartsWith("LCGoL.Overlay.dll", StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _stop.Set();
}
