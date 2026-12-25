using System.Text.Json;
using System.Text.Json.Serialization;

namespace LCGoL.Core.Leaderboards;

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(RunRecord))]
internal sealed partial class RunJson : JsonSerializerContext;

/// <summary>
/// Every finished attempt on this PC, one JSON object per line. Files are read and written in the
/// background, so nothing here makes the game wait.
/// </summary>
public sealed class RunHistory : ILeaderboardSource
{
    private readonly string _path;
    private readonly Action<Exception> _onError;
    private readonly Lock _lock = new();
    private volatile IReadOnlyList<RunRecord> _entries = [];
    private Task _io;

    public RunHistory(string path, Action<Exception> onError)
    {
        _path = path;
        _onError = onError;
        _io = Task.Run(Load);
    }

    public IReadOnlyList<RunRecord> Entries => _entries;

    /// <summary>Completes once loading and every write asked for so far are done.</summary>
    public Task Completion
    {
        get
        {
            lock (_lock)
                return _io;
        }
    }

    /// <summary>The run is visible in <see cref="Entries"/> at once, and written to disk afterwards.</summary>
    public void Add(RunRecord run)
    {
        lock (_lock)
        {
            _entries = [.. _entries, run];
            _io = _io.ContinueWith(_ => Append(run), TaskScheduler.Default);
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
                return;

            var loaded = new List<RunRecord>();
            foreach (var line in File.ReadLines(_path))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    if (JsonSerializer.Deserialize(line, RunJson.Default.RunRecord) is { } run)
                        loaded.Add(run);
                }
                catch (JsonException e)
                {
                    _onError(e); // One damaged line must not lose the rest of the history.
                }
            }

            lock (_lock)
                _entries = [.. loaded, .. _entries]; // Keep anything added while loading.
        }
        catch (Exception e)
        {
            _onError(e);
        }
    }

    private void Append(RunRecord run)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);

            // A write cut short leaves no line ending; start a new line rather than damage this run too.
            using var file = new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
            bool needsNewLine = false;
            if (file.Length > 0)
            {
                file.Seek(-1, SeekOrigin.End);
                needsNewLine = file.ReadByte() != '\n';
            }

            file.Seek(0, SeekOrigin.End);
            using var writer = new StreamWriter(file);
            if (needsNewLine)
                writer.Write('\n');

            writer.Write(JsonSerializer.Serialize(run, RunJson.Default.RunRecord));
            writer.Write('\n');
        }
        catch (Exception e)
        {
            _onError(e);
        }
    }
}
