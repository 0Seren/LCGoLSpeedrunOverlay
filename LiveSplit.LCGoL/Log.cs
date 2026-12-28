namespace LiveSplit.LCGoL;

/// <summary>Writes to livesplit.log, beside the overlay's log.</summary>
internal static class Log
{
    private const long MaximumSize = 1024 * 1024;

    private static readonly string FilePath = Path.Combine(Path.GetTempPath(), "LCGoLOverlay", "livesplit.log");
    private static readonly object Gate = new();
    private static string? _lastOnce;

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                if (new FileInfo(FilePath) is { Exists: true, Length: > MaximumSize })
                    File.Delete(FilePath);

                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}{Environment.NewLine}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Timing the run matters more than the log.
        }
    }

    /// <summary>For something that would otherwise be repeated many times a second.</summary>
    public static void WriteOnce(string message)
    {
        if (message == _lastOnce)
            return;

        _lastOnce = message;
        Write(message);
    }
}
