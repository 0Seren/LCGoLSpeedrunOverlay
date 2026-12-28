using System.Diagnostics;
using System.Web.Script.Serialization;
using LCGoL.Core.Settings;

namespace LiveSplit.LCGoL;

/// <summary>
/// The overlay's settings file, which the overlay in the game also reads and changes. SettingsStore is its
/// counterpart there; .NET Framework lacks the JSON library that uses.
/// </summary>
internal sealed class SharedSettings
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(0.5);

    private readonly string _path = Path.Combine(DataFolder.FullPath, "settings.json");
    private readonly JavaScriptSerializer _json = new();
    private long? _lastLook;
    private DateTime _seen;

    public SharedSettings() => Refresh();

    public OverlaySettings Current { get; private set; } = new();

    /// <summary>Call often. Takes up what has been changed in the game.</summary>
    /// <returns>True if something was.</returns>
    public bool Refresh()
    {
        if (_lastLook is { } last && TimeProvider.System.GetElapsedTime(last) < RefreshInterval)
            return false;

        _lastLook = Stopwatch.GetTimestamp();
        try
        {
            var written = File.GetLastWriteTimeUtc(_path);
            if (written == _seen || !File.Exists(_path))
                return false;

            _seen = written;
            var settings = _json.Deserialize<OverlaySettings>(File.ReadAllText(_path));
            if (settings is null || settings == Current)
                return false;

            Current = settings;
            return true;
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Log.WriteOnce($"Settings could not be read: {e.Message}");
            return false;
        }
    }

    public void Change(OverlaySettings settings)
    {
        if (settings == Current)
            return;

        Current = settings;
        try
        {
            // In one step, so that the overlay never reads half a file.
            Directory.CreateDirectory(DataFolder.FullPath);
            var unfinished = $"{_path}.{Process.GetCurrentProcess().Id}.tmp";
            File.WriteAllText(unfinished, _json.Serialize(settings));
            if (File.Exists(_path))
                File.Replace(unfinished, _path, null);
            else
                File.Move(unfinished, _path);
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Log.Write($"Settings could not be saved: {e.Message}");
        }
    }

    private static bool IsFileProblem(Exception e) =>
        e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException;
}
