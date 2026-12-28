using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace LCGoL.Core.Leaderboards;

/// <summary>
/// A list kept in a file, one JSON object per line. The file is read and written in the background, so
/// nothing here makes the game wait.
/// </summary>
public class JsonLinesStore<T> where T : class
{
    private readonly string _path;
    private readonly JsonTypeInfo<T> _type;
    private readonly Action<Exception> _onError;
    private readonly Lock _lock = new();
    private volatile IReadOnlyList<T> _entries = [];
    private Task _io;

    public JsonLinesStore(string path, JsonTypeInfo<T> type, Action<Exception> onError)
    {
        _path = path;
        _type = type;
        _onError = onError;
        _io = Task.Run(Load);
    }

    /// <summary>A list that is replaced, never changed, so it is safe to hold while reading it.</summary>
    public IReadOnlyList<T> Entries => _entries;

    /// <summary>Completes once loading and every write asked for so far are done.</summary>
    public Task Completion
    {
        get
        {
            lock (_lock)
                return _io;
        }
    }

    /// <summary>The item is visible in <see cref="Entries"/> at once, and written to disk afterwards.</summary>
    public void Add(T item)
    {
        lock (_lock)
        {
            _entries = [.. _entries, item];
            _io = _io.ContinueWith(_ => Append(item), TaskScheduler.Default);
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
                return;

            var loaded = new List<T>();
            foreach (var line in File.ReadLines(_path))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    if (JsonSerializer.Deserialize(line, _type) is { } item)
                        loaded.Add(item);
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

    private void Append(T item)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);

            // A write cut short leaves no line ending; start a new line rather than damage this one too.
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

            writer.Write(JsonSerializer.Serialize(item, _type));
            writer.Write('\n');
        }
        catch (Exception e)
        {
            _onError(e);
        }
    }
}
