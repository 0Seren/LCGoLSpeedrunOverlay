using System.ComponentModel;
using System.Diagnostics;

namespace LiveSplit.LCGoL;

/// <summary>
/// Runs the stand-alone launcher without a window, which puts the overlay in the game. Closing the
/// launcher's input stops it, and Windows does that for us should LiveSplit crash.
/// </summary>
internal sealed class OverlayLauncher : IDisposable
{
    private int? _gameId;

    // Unpacking and starting take a moment, so they happen in the background, one after another.
    private Task<Process?> _launcher = Task.FromResult<Process?>(null);

    /// <summary>Call often. Starts the overlay in a game it is not in yet, and stops it when given null.</summary>
    public void Update(int? gameId)
    {
        if (gameId == _gameId)
            return;

        _gameId = gameId;
        _launcher = _launcher.ContinueWith(previous =>
        {
            Stop(previous.Result);
            return gameId is null ? null : Start();
        }, TaskScheduler.Default);
    }

    private static Process? Start()
    {
        try
        {
            if (OverlayBundle.Unpack() is not { } folder)
            {
                Log.Write("This build of the autosplitter has no overlay in it.");
                return null;
            }

            var process = new Process
            {
                StartInfo = new ProcessStartInfo(Path.Combine(folder, OverlayBundle.LauncherName))
                {
                    WorkingDirectory = folder,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                },
                EnableRaisingEvents = true,
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    Log.Write($"Launcher: {e.Data}");
            };
            process.Exited += (_, _) => Log.Write("The overlay's launcher has ended.");
            process.Start();
            process.BeginErrorReadLine();
            Log.Write($"Started the overlay from {folder}.");
            return process;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or Win32Exception)
        {
            // Antivirus refusing to let it run ends up here too.
            Log.Write($"Could not start the overlay: {e.Message}");
            return null;
        }
    }

    private static void Stop(Process? launcher)
    {
        try
        {
            launcher?.StandardInput.Close();
        }
        catch (IOException)
        {
            // It ended first.
        }
    }

    public void Dispose() => Update(null);
}
