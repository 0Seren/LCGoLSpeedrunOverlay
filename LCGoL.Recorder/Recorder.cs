using System.Runtime.InteropServices;
using LCGoL.Core.Game;
using LCGoL.Core.Recording;

namespace LCGoL.Recorder;

/// <summary>Turns the game's messages into video files.</summary>
internal sealed class Recorder(int gameProcessId, Action<string> log) : IDisposable
{
    private Mp4Writer? _video;
    private GameAudio? _audio;
    private string _path = "";
    private long? _start;
    private int _frames;
    private int _loudest;
    private VideoTimeline _timeline = new();
    private Message? _result;
    private long _latestEnd;
    private int _refused;

    // How long a picture or sound may take to get here. Only what is later than this is filled in for.
    private const long Delay = RecordingClock.PerSecond / 2;

    // Made ahead of time, so that nothing is created just as a level starts.
    private (Mp4Writer Video, GameAudio? Audio, string Path, int Width, int Height)? _ready;

    public void Handle(in Message message, ReadOnlySpan<byte> payload)
    {
        switch (message.Kind)
        {
            case MessageKind.Start:
                StopCurrent();
                Begin(new string(MemoryMarshal.Cast<byte, char>(payload)), message.Width, message.Height);
                _latestEnd = message.HoldUntil;
                break;

            case MessageKind.Frame when _video is not null:
                if (_video.IsBehind)
                {
                    _refused++; // The picture before it is held instead.
                    break;
                }

                _start ??= message.Time;
                if (_timeline.Place(message.Time - _start.Value) is { } place)
                {
                    _video.WriteFrame(payload, place);
                    _frames++;
                    KeepSoundUp(_video);
                }

                break;

            case MessageKind.Prepare when _video is null:
                Prepare(new string(MemoryMarshal.Cast<byte, char>(payload)), message.Width, message.Height);
                break;

            case MessageKind.Result:
                _result = message;
                break;

            case MessageKind.End:
                Stop(message.Keep != 0, message.HoldUntil);
                break;
        }
    }

    /// <summary>
    /// Holds the last picture while the game shows none, as when it is tabbed out of. Call whenever there is no
    /// message. Filling a long pause only at its end would hand the encoder minutes of video at once.
    /// </summary>
    public void FillPause(long now)
    {
        // Tabbed out of on the Level Complete screen, the game cannot say that the video is over. It is.
        if (_result is { } result && now - Delay >= result.HoldUntil)
        {
            StopCurrent();
            return;
        }

        if (_video is null || _start is not { } start || _video.IsBehind)
            return;

        // The game cannot end a recording that has gone on too long while it is not running.
        _video.Hold(Math.Min(now - Delay, _latestEnd) - start);
        KeepSoundUp(_video);
    }

    private void KeepSoundUp(Mp4Writer video) => video.PadAudio(video.VideoEnd - (_audio is null ? 0 : Delay));

    public void ReadAudio()
    {
        // Sound captured while waiting belongs to no video.
        _ready?.Audio?.Read((_, _) => { });

        // Until the first picture says when the video begins, leave the sound where it is.
        if (_start is null)
            return;

        long end = _result?.HoldUntil ?? long.MaxValue;
        _audio?.Read((sound, time) =>
        {
            if (time >= end)
                return;

            foreach (short sample in MemoryMarshal.Cast<byte, short>(sound))
                _loudest = Math.Max(_loudest, Math.Abs((int)sample));

            _video?.WriteAudio(sound, time - _start.Value);
        });
    }

    public void Dispose() => Recover();

    /// <summary>
    /// Ends whatever is under way, after an error too, leaving things ready for the next video. A finished
    /// level is kept if its video can still be completed. Does not throw.
    /// </summary>
    public void Recover()
    {
        Try(StopCurrent);
        Try(DropPrepared);

        void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                log($"While stopping: {e.Message}");
            }
        }
    }

    /// <summary>A finished level is still kept if the game goes before saying the video is over.</summary>
    private void StopCurrent() => Stop(_result is not null, _result?.HoldUntil ?? 0);

    private void Prepare(string path, int width, int height)
    {
        if (Fits(path, width, height))
            return;

        DropPrepared();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        RemoveLeftovers(Path.GetDirectoryName(path)!);

        GameAudio? audio = null;
        try
        {
            audio = new GameAudio(gameProcessId);
        }
        catch (Exception e)
        {
            log($"No sound in this video: {e.Message}");
        }

        try
        {
            _ready = (new Mp4Writer(path, width, height), audio, path, width, height);
        }
        catch
        {
            audio?.Dispose();
            System.IO.File.Delete(path);
            throw;
        }

        log("Ready for the next video.");
    }

    private bool Fits(string path, int width, int height) => _ready is { } ready
        && ready.Width == width && ready.Height == height
        && Path.GetDirectoryName(ready.Path) == Path.GetDirectoryName(path);

    private void DropPrepared()
    {
        if (_ready is not { } ready)
            return;

        _ready = null;
        ready.Audio?.Dispose();
        ready.Video.Dispose();
        System.IO.File.Delete(ready.Path);
    }

    private void Begin(string path, int width, int height)
    {
        _start = null;
        _frames = 0;
        _loudest = 0;
        _timeline = new();
        _refused = 0;
        _result = null;
        if (!Fits(path, width, height))
            Prepare(path, width, height);

        (_video, _audio, _path, _, _) = _ready!.Value;
        _ready = null;
        log($"Recording {width}x{height} to {_path}");
    }

    private void File(in Message result)
    {
        var attempt = new RecordedAttempt((GameLevel)result.Level, result.Players,
            TimeSpan.FromMilliseconds(result.ResultMilliseconds), DateTimeOffset.Now, result.Valid != 0);

        // The working file is in a folder of the library.
        var library = new VideoLibrary(Path.GetDirectoryName(Path.GetDirectoryName(_path))!);
        library.Keep(_path, attempt, result.FolderLimit);
        log($"Filed under {attempt.Level}: {attempt.Time:m\\:ss\\.fff}. Videos now take {library.TotalSize() / 1_000_000} MB.");
    }

    // What a crash left in the working folder, once it is old enough that nobody is looking for it.
    private static void RemoveLeftovers(string folder)
    {
        if (Path.GetFileName(folder) != ".recording")
            return;

        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*.mp4"))
        {
            if (file.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-1))
                file.Delete();
        }
    }

    private void Stop(bool keep, long holdUntil)
    {
        if (_video is null)
            return;

        bool saved = false;
        try
        {
            ReadAudio();
            if (keep && _start is { } start)
            {
                _video.Hold(holdUntil - start);
                _video.Finish();
                saved = true;
                log($"Saved {_path}: {_frames} frames, {TimeSpan.FromTicks(_video.VideoEnd):m\\:ss\\.fff}, " +
                    $"{new FileInfo(_path).Length / 1_000_000} MB, loudest sound {_loudest * 100 / short.MaxValue}%, " +
                    $"{_timeline.Missing} pictures repeated to fill gaps (longest {_timeline.LongestGap} frames), " +
                    $"{_refused} left out because the encoder was behind");
            }
        }
        finally
        {
            _audio?.Dispose();
            _audio = null;
            _video.Dispose();
            _video = null;

            // One that could not be completed does not play, and must not take the place of one that does.
            if (!saved)
            {
                _result = null;
                System.IO.File.Delete(_path);
                log($"Discarded {Path.GetFileName(_path)}");
            }
        }

        if (_result is { } result)
        {
            _result = null;
            File(result);
        }
    }
}
