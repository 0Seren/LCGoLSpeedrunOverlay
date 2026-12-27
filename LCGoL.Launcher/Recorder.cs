using System.Diagnostics;

namespace LCGoL.Launcher;

/// <summary>The video recorder process, if it is beside the launcher.</summary>
internal sealed class Recorder(Process process) : IDisposable
{
    public static Recorder? TryStart(int gameProcessId)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "LCGoL.Recorder.exe");
        if (!File.Exists(path))
            return null;

        var start = new ProcessStartInfo(path, [gameProcessId.ToString()])
        {
            UseShellExecute = false,
            RedirectStandardInput = true, // Closing it tells the recorder to stop.
        };
        return Process.Start(start) is { } process ? new Recorder(process) : null;
    }

    public void Stop()
    {
        process.StandardInput.Close();
        process.WaitForExit(TimeSpan.FromSeconds(10));
    }

    public void Dispose() => process.Dispose();
}
