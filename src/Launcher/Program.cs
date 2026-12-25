using System.Diagnostics;
using LCGoL.Launcher;

const string overlayName = "LCGoL.Overlay.dll";

var source = Path.Combine(AppContext.BaseDirectory, overlayName);
if (!File.Exists(source))
{
    Console.Error.WriteLine($"{overlayName} was not found next to the launcher. Run src\\build.ps1 and check that it succeeds.");
    PauseBeforeClosing();
    return 1;
}

// A double-clicked console window closes on exit, which would hide what went wrong.
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    Console.Error.WriteLine(e.ExceptionObject);
    PauseBeforeClosing();
    Environment.Exit(1);
};

Console.WriteLine("Waiting for lcgol.exe...");
Process? game;
while ((game = Process.GetProcessesByName("lcgol").FirstOrDefault()) is null || game.MainWindowHandle == 0)
    Thread.Sleep(250);

var workDirectory = Path.Combine(Path.GetTempPath(), "LCGoLOverlay");
var logPath = Path.Combine(workDirectory, "overlay.log");

// Turn off any overlay left over from an earlier launcher run.
StopAll(game);

// The game keeps the DLL locked until it exits, so inject a copy and leave the build output free.
var copyDirectory = Path.Combine(workDirectory, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
Directory.CreateDirectory(copyDirectory);
var copy = Path.Combine(copyDirectory, overlayName);
File.Copy(source, copy);

var logStart = File.Exists(logPath) ? new FileInfo(logPath).Length : 0;
RemoteProcess.Load(game, copy);
game.Refresh();
var module = Overlays(game).Single(m => string.Equals(m.FileName, copy, StringComparison.OrdinalIgnoreCase));
var flags = args.Contains("--protection-patch") ? 1 : 0;
var result = RemoteProcess.Call(game, module, "LCGoL_Start", flags);
Console.WriteLine(result == 0 ? "Overlay started. Press Enter to stop it." : "The overlay failed to start, see the log below.");

var stopRequested = Task.Run(Console.ReadLine);
while (!stopRequested.IsCompleted && !game.HasExited)
{
    logStart = PrintNewLines(logPath, logStart);
    Thread.Sleep(500);
}

if (!game.HasExited)
    StopAll(game);

PrintNewLines(logPath, logStart);

// Keep the window, and the log in it, until the user has read it. If the game exited, the first
// ReadLine is still waiting, so wait on that one instead of starting a second.
if (!stopRequested.IsCompleted)
{
    Console.WriteLine("Press Enter to close.");
    stopRequested.Wait();
}
else
{
    PauseBeforeClosing();
}

return (int)result;

static void PauseBeforeClosing()
{
    if (Console.IsInputRedirected)
        return;

    Console.WriteLine("Press Enter to close.");
    Console.ReadLine();
}

static IEnumerable<ProcessModule> Overlays(Process process) =>
    process.Modules.Cast<ProcessModule>().Where(m => m.ModuleName.Equals("LCGoL.Overlay.dll", StringComparison.OrdinalIgnoreCase));

static void StopAll(Process process)
{
    process.Refresh();
    foreach (var overlay in Overlays(process).ToList())
        RemoteProcess.Call(process, overlay, "LCGoL_Stop", 0);
}

static long PrintNewLines(string path, long position)
{
    if (!File.Exists(path))
        return position;

    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    stream.Position = position;
    Console.Write(new StreamReader(stream).ReadToEnd());
    return stream.Position;
}
