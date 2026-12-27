using System.Runtime.InteropServices;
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

    public void Handle(in Message message, ReadOnlySpan<byte> payload)
    {
        switch (message.Kind)
        {
            case MessageKind.Start:
                Stop(keep: false, 0);
                Begin(new string(MemoryMarshal.Cast<byte, char>(payload)), message.Width, message.Height);
                break;

            case MessageKind.Frame when _video is not null:
                _start ??= message.Time;
                if (_timeline.Place(message.Time - _start.Value) is { } place)
                {
                    _video.WriteFrame(payload, place);
                    _frames++;
                }

                break;

            case MessageKind.End:
                Stop(message.Keep != 0, message.HoldUntil);
                break;
        }
    }

    public void ReadAudio()
    {
        // Until the first picture says when the video begins, leave the sound where it is.
        if (_start is null)
            return;

        _audio?.Read((sound, time) =>
        {
            foreach (short sample in MemoryMarshal.Cast<byte, short>(sound))
                _loudest = Math.Max(_loudest, Math.Abs((int)sample));

            _video?.WriteAudio(sound, time - _start.Value);
        });
    }

    public void Dispose() => Stop(keep: false, 0);

    private void Begin(string path, int width, int height)
    {
        _path = path;
        _start = null;
        _frames = 0;
        _loudest = 0;
        _timeline = new();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            _audio = new GameAudio(gameProcessId);
        }
        catch (Exception e)
        {
            log($"No sound in this video: {e.Message}");
        }

        _video = new Mp4Writer(path, width, height);
        log($"Recording {width}x{height} to {path}");
    }

    private void Stop(bool keep, long holdUntil)
    {
        if (_video is null)
            return;

        try
        {
            ReadAudio();
            if (keep && _start is { } start)
            {
                _video.Hold(holdUntil - start);
                _video.Finish();
                log($"Saved {_path}: {_frames} frames, {TimeSpan.FromTicks(_video.VideoEnd):m\\:ss\\.fff}, " +
                    $"{new FileInfo(_path).Length / 1_000_000} MB, loudest sound {_loudest * 100 / short.MaxValue}%, " +
                    $"{_timeline.Missing} pictures repeated to fill gaps (longest {_timeline.LongestGap} frames)");
            }
            else
            {
                keep = false;
            }
        }
        finally
        {
            _audio?.Dispose();
            _audio = null;
            _video.Dispose();
            _video = null;

            if (!keep)
            {
                File.Delete(_path);
                log($"Discarded {Path.GetFileName(_path)}");
            }
        }
    }
}
