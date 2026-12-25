namespace LCGoL.Launcher;

/// <summary>Stops the temp folder growing for as long as the overlay is used.</summary>
internal static class Housekeeping
{
    private const long MaxLogBytes = 1024 * 1024;

    /// <summary>
    /// Removes the DLL copies of earlier launches. A game that is still running keeps its copy locked, so
    /// that one stays until a later time.
    /// </summary>
    public static void RemoveOldCopies(string workDirectory)
    {
        if (!Directory.Exists(workDirectory))
            return;

        foreach (var copy in Directory.GetDirectories(workDirectory))
            Ignoring(() => Directory.Delete(copy, recursive: true));
    }

    /// <summary>Starts a new log once it is large, keeping one old one.</summary>
    public static void RotateLog(string log)
    {
        Ignoring(() =>
        {
            if (File.Exists(log) && new FileInfo(log).Length > MaxLogBytes)
                File.Move(log, Path.ChangeExtension(log, ".old.log"), overwrite: true);
        });
    }

    // Tidying up must never stop the overlay from starting.
    private static void Ignoring(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
