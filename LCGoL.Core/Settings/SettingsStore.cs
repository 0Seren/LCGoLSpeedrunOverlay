using System.Text.Json;
using System.Text.Json.Serialization;

namespace LCGoL.Core.Settings;

/// <summary>
/// Keeps the settings in a file, which LiveSplit's settings page also changes. Saving happens off the
/// calling thread.
/// </summary>
public sealed class SettingsStore
{
    private readonly string _path;
    private readonly Action<Exception> _onError;
    private readonly Lock _lock = new();
    private volatile OverlaySettings _current;
    private DateTime _seen;

    public SettingsStore(string path, Action<Exception> onError)
    {
        _path = path;
        _onError = onError;
        _seen = File.GetLastWriteTimeUtc(path);
        _current = Load() ?? new OverlaySettings();
    }

    /// <summary>Never changes in place: a new object means something was changed.</summary>
    public OverlaySettings Current => _current;

    /// <summary>Finishes when every change made so far has been saved.</summary>
    public Task Completion { get; private set; } = Task.CompletedTask;

    public void Change(OverlaySettings settings)
    {
        lock (_lock)
        {
            _current = settings;
            Completion = Completion.ContinueWith(_ => Save(settings), TaskScheduler.Default);
        }
    }

    /// <summary>Takes up changes made to the file by others. Reads the disk, so keep it off the render thread.</summary>
    public void Refresh()
    {
        lock (_lock)
        {
            // Until ours are saved, the file is older than what we have.
            if (!Completion.IsCompleted)
                return;

            var written = File.GetLastWriteTimeUtc(_path);
            if (written == _seen)
                return;

            _seen = written;
            if (Load() is { } settings && settings != _current)
                _current = settings;
        }
    }

    /// <returns>Null if there is no file, or it cannot be read.</returns>
    private OverlaySettings? Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                return JsonSerializer.Deserialize(File.ReadAllText(_path), SettingsJson.Default.OverlaySettings);
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            _onError(e);
        }

        return null;
    }

    private void Save(OverlaySettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

            // In one step, so that nobody reads half a file.
            var unfinished = $"{_path}.{Environment.ProcessId}.tmp";
            File.WriteAllText(unfinished, JsonSerializer.Serialize(settings, SettingsJson.Default.OverlaySettings));
            File.Move(unfinished, _path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _onError(e);
        }
    }
}

[JsonSerializable(typeof(OverlaySettings))]
internal sealed partial class SettingsJson : JsonSerializerContext;
