using System.Diagnostics;
using LCGoL.Launcher;

// Started by another program, such as the LiveSplit autosplitter: nobody sees this window, and that program
// closes our input, or ends, when the overlay is to stop.
bool unattended = Console.IsInputRedirected;

// A double-clicked console window closes on exit, which would hide what went wrong.
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    Console.Error.WriteLine(e.ExceptionObject);
    WaitForEnter();
    Environment.Exit(1);
};

var workDirectory = Path.Combine(Path.GetTempPath(), "LCGoLOverlay");
var logPath = Path.Combine(workDirectory, "overlay.log");
var enter = unattended ? Task.Run(Console.ReadLine) : null;

// Two launchers would run two recorders for one game. One started by LiveSplit waits its turn.
using var onlyOne = new Mutex(false, "LCGoLOverlayLauncher");
if (!TryTake(onlyOne, TimeSpan.Zero))
{
    Console.Error.WriteLine("The overlay is already running, from LiveSplit or another launcher window.");
    if (enter is null)
    {
        WaitForEnter();
        return 1;
    }

    while (!TryTake(onlyOne, TimeSpan.FromMilliseconds(250)))
    {
        if (enter.IsCompleted)
            return 0;
    }
}

// Only now, as another launcher would be using them.
Housekeeping.RemoveOldCopies(workDirectory);
Housekeeping.RotateLog(logPath);

var builtDll = Path.Combine(AppContext.BaseDirectory, OverlayInjector.DllName);
if (!File.Exists(builtDll))
{
    Console.Error.WriteLine($"{OverlayInjector.DllName} was not found. Keep it in the same folder as the launcher.");
    WaitForEnter();
    return 1;
}

Console.WriteLine("Waiting for lcgol.exe...");
Process? game;
while ((game = Process.GetProcessesByName("lcgol").FirstOrDefault()) is null || game.MainWindowHandle == 0)
{
    if (enter is { IsCompleted: true })
        return 0;

    Thread.Sleep(250);
}

// The game may have been there all along. If we were told to stop while waiting for the last launcher, that
// shows as soon as the input is read.
if (enter?.Wait(TimeSpan.FromMilliseconds(250)) == true)
    return 0;

var recorderLogPath = Path.Combine(workDirectory, "recorder.log");
Housekeeping.RotateLog(recorderLogPath);
var recorderLog = new LogTail(recorderLogPath);
using var recorder = Recorder.TryStart(game.Id);
var log = new LogTail(logPath);
var injector = new OverlayInjector(game, workDirectory);

bool started = injector.Start(builtDll);
Console.WriteLine(started ? "Overlay started. Press Enter to stop it." : "The overlay failed to start, see the log below.");

enter ??= Task.Run(Console.ReadLine);
while (!enter.IsCompleted && !game.HasExited)
{
    recorderLog.PrintNewLines();
    log.PrintNewLines();
    Thread.Sleep(500);
}

if (!game.HasExited)
{
    injector.StopAll();
    Thread.Sleep(250); // The game stops the overlay on its next frame; give it time to log that.
}

recorder?.Stop();
recorderLog.PrintNewLines();
log.PrintNewLines();

// If the game has gone, so can the copy it was using.
Housekeeping.RemoveOldCopies(workDirectory);

// This window may stay open long after, which must not keep the next launcher from starting.
onlyOne.ReleaseMutex();
if (unattended)
    return started ? 0 : 1;

// Keep the window, and the log in it, until the user has read it. If the game exited, the first
// ReadLine is still waiting, so wait on that one instead of starting a second.
if (enter.IsCompleted)
{
    WaitForEnter();
}
else
{
    Console.WriteLine("Press Enter to close.");
    enter.Wait();
}

return started ? 0 : 1;

static bool TryTake(Mutex mutex, TimeSpan patience)
{
    try
    {
        return mutex.WaitOne(patience);
    }
    catch (AbandonedMutexException)
    {
        return true; // The last launcher was closed by force. It is ours now.
    }
}

static void WaitForEnter()
{
    if (Console.IsInputRedirected)
        return;

    Console.WriteLine("Press Enter to close.");
    Console.ReadLine();
}
