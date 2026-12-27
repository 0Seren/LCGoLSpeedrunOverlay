using System.Diagnostics;
using LCGoL.Core.Recording;
using LCGoL.Overlay.Diagnostics;
using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// The game's end of recording: copies each presented frame to the recorder process. Nothing here waits
/// for the graphics card or the recorder; a frame there is no room for is dropped. A failure stops the
/// recording, not the overlay.
/// </summary>
internal sealed class VideoRecorder : IDisposable
{
    private const long FrameInterval = RecordingClock.PerSecond / 60;

    private FrameSender? _sender;
    private FrameCopier? _copier;
    private string? _path;
    private bool _announced;
    private int _width, _height;
    private long _due;

    // Time taken on the game's render thread.
    private int _frames, _skipped;
    private double _total, _worst;

    public void Start(string path)
    {
        if (_sender is null && FrameChannel.TryOpen(FrameChannel.NameFor(Environment.ProcessId)) is { } channel)
            _sender = new FrameSender(channel);

        if (_sender is null)
        {
            Log.Write("Not recording: the recorder is not running.");
            return;
        }

        _sender.TakeStatistics();
        _path = path;
        _announced = false;
        _due = 0;
        _frames = _skipped = 0;
        _total = _worst = 0;
        Log.Write($"Recording to {path}");
    }

    public void End(bool keep, long holdUntil)
    {
        if (_path is null)
            return;

        // Frames still being copied by the card are left behind.
        Release();
        if (_announced)
        {
            _sender!.Send(new Message
            {
                Kind = MessageKind.End,
                Time = RecordingClock.Now,
                HoldUntil = holdUntil,
                Keep = keep ? 1 : 0,
            });
        }

        var (sent, dropped, copying) = _sender!.TakeStatistics();
        Log.Write($"Recording {(keep ? "finished" : "discarded")}: {sent} frames, {dropped + _skipped} dropped. " +
                  $"The game spent {(_frames > 0 ? _total / _frames : 0):0.0} ms a frame on it, {_worst:0.0} ms at worst; " +
                  $"another thread copied for {copying:0.0} ms a frame.");
        _path = null;
    }

    /// <summary>Call as each frame is about to be shown.</summary>
    public void Capture(Device9 device)
    {
        if (_path is null)
            return;

        try
        {
            long started = Stopwatch.GetTimestamp();
            Collect();

            long now = RecordingClock.Now;
            if (now >= _due - FrameInterval / 8)
            {
                _due = now - _due > FrameInterval ? now + FrameInterval : _due + FrameInterval;
                Begin(device, now);
            }

            double milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _frames++;
            _total += milliseconds;
            _worst = Math.Max(_worst, milliseconds);
        }
        catch (Exception e)
        {
            Log.Write($"Recording stopped: {e.Message}");
            End(keep: false, 0);
        }
    }

    /// <summary>Releases video memory, which a device reset requires. It is recreated when next needed.</summary>
    public void Release()
    {
        if (_copier is null)
            return;

        _sender?.FinishFrames();
        while (_sender?.TryTakeDone(out _) == true)
        {
            // Disposing the copier unlocks them.
        }

        _copier.Dispose();
        _copier = null;
    }

    public void Dispose()
    {
        End(keep: false, 0);
        _sender?.Dispose();
        _sender = null;
    }

    /// <summary>Gives back the buffers that have been sent, and sends on those the card has filled.</summary>
    private void Collect()
    {
        if (_copier is null)
            return;

        while (_sender!.TryTakeDone(out int buffer))
            _copier.Release(buffer);

        while (_copier.TryTake(out var frame))
            _sender.SendFrame(_copier.Width, _copier.Height, frame);
    }

    private void Begin(Device9 device, long now)
    {
        if (!device.TryGetBackBuffer(out nint backBuffer))
            return;

        try
        {
            if (!_announced)
            {
                if (!Surface9.TryGetSize(backBuffer, out int width, out int height))
                    return;

                double scale = Math.Min(1, Math.Min(1920.0 / width, 1080.0 / height));
                _width = (int)(width * scale) & ~1;
                _height = (int)(height * scale) & ~1;
                _sender!.Send(new Message { Kind = MessageKind.Start, Width = _width, Height = _height }, _path!);
                _announced = true;
            }

            _copier ??= new FrameCopier(device, _width, _height);
            if (!_copier.TryBegin(backBuffer, now))
                _skipped++;
        }
        finally
        {
            // Holding a back buffer reference would make the game's next Reset fail.
            Com.Release(backBuffer);
        }
    }
}
