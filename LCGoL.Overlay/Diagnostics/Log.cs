namespace LCGoL.Overlay.Diagnostics;

internal static class Log
{
    private static readonly string _path = Path.Combine(Path.GetTempPath(), "LCGoLOverlay", "overlay.log");
    private static readonly Lock _lock = new();

    public static void Write(string message)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                using var stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(stream);
                writer.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {message}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Logging must never take the game down.
        }
    }
}
