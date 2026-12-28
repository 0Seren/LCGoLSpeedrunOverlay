using System.Diagnostics;
using LCGoL.Launcher;

// A double-clicked console window closes on exit, which would hide what went wrong.
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    Console.Error.WriteLine(e.ExceptionObject);
    WaitForEnter();
    Environment.Exit(1);
};

var workDirectory = Path.Combine(Path.GetTempPath(), "LCGoLOverlay");
var logPath = Path.Combine(workDirectory, "overlay.log");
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
    Thread.Sleep(250);

var recorderLogPath = Path.Combine(workDirectory, "recorder.log");
Housekeeping.RotateLog(recorderLogPath);
var recorderLog = new LogTail(recorderLogPath);
using var recorder = Recorder.TryStart(game.Id);
var log = new LogTail(logPath);
var injector = new OverlayInjector(game, workDirectory);

bool started = injector.Start(builtDll);
Console.WriteLine(started ? "Overlay started. Press Enter to stop it." : "The overlay failed to start, see the log below.");

var enter = Task.Run(Console.ReadLine);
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

static void WaitForEnter()
{
    if (Console.IsInputRedirected)
        return;

    Console.WriteLine("Press Enter to close.");
    Console.ReadLine();
}
