using System.Runtime.InteropServices;
using LCGoL.Core.Recording;

namespace LCGoL.Recorder;

/// <summary>Turns the game's messages into video files.</summary>
internal sealed unsafe class Recorder(int gameProcessId, Action<string> log) : IDisposable
{
    private Mp4Writer? _video;
    private GameAudio? _audio;
    private string _path = "";
    private long? _start;
    private int _frames;
    private int _loudest;

    public void Handle(in Message message, byte* payload)
    {
        switch (message.Kind)
        {
            case MessageKind.Start:
                Stop(keep: false, 0);
                Begin(new string((char*)payload, 0, message.PayloadLength / sizeof(char)), message.Width, message.Height);
                break;

            case MessageKind.Frame when _video is not null:
                _start ??= message.Time;
                _video.WriteFrame(new ReadOnlySpan<byte>(payload, message.PayloadLength), message.Time - _start.Value);
                _frames++;
                break;

            case MessageKind.End:
                Stop(message.Keep != 0, message.HoldUntil);
                break;
        }
    }

    public void ReadAudio()
    {
        _audio?.Read((sound, time) =>
        {
            if (_start is not { } start)
                return;

            foreach (short sample in MemoryMarshal.Cast<byte, short>(sound))
                _loudest = Math.Max(_loudest, Math.Abs((int)sample));

            _video?.WriteAudio(sound, time - start);
        });
    }

    public void Dispose() => Stop(keep: false, 0);

    private void Begin(string path, int width, int height)
    {
        _path = path;
        _start = null;
        _frames = 0;
        _loudest = 0;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _video = new Mp4Writer(path, width, height);
        log($"Recording {width}x{height} to {path}");

        try
        {
            _audio = new GameAudio(gameProcessId);
        }
        catch (Exception e)
        {
            log($"No sound in this video: {e.Message}");
        }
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
                    $"{new FileInfo(_path).Length / 1_000_000} MB, loudest sound {_loudest * 100 / short.MaxValue}%");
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
