using System.Text.Json;
using System.Text.Json.Serialization;

namespace LCGoL.Core.Settings;

/// <summary>Keeps the settings in a file. Saving happens off the calling thread.</summary>
public sealed class SettingsStore
{
    private readonly string _path;
    private readonly Action<Exception> _onError;

    public SettingsStore(string path, Action<Exception> onError)
    {
        _path = path;
        _onError = onError;
        Current = Load();
    }

    public OverlaySettings Current { get; private set; }

    /// <summary>Finishes when every change made so far has been saved.</summary>
    public Task Completion { get; private set; } = Task.CompletedTask;

    public void Change(OverlaySettings settings)
    {
        Current = settings;
        Completion = Completion.ContinueWith(_ => Save(settings), TaskScheduler.Default);
    }

    private OverlaySettings Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                return JsonSerializer.Deserialize(File.ReadAllText(_path), SettingsJson.Default.OverlaySettings)
                       ?? new OverlaySettings();
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            _onError(e);
        }

        return new OverlaySettings();
    }

    private void Save(OverlaySettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(settings, SettingsJson.Default.OverlaySettings));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _onError(e);
        }
    }
}

[JsonSerializable(typeof(OverlaySettings))]
internal sealed partial class SettingsJson : JsonSerializerContext;
