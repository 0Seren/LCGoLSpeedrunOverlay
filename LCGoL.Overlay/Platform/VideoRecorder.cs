using System.Diagnostics;
using System.Runtime.InteropServices;
using LCGoL.Core.Recording;
using LCGoL.Overlay.Diagnostics;
using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// The game's end of recording: copies each presented frame to the recorder process. Nothing here waits
/// for the recorder; a frame it has no room for is dropped. A failure stops the recording, not the overlay.
/// </summary>
internal sealed unsafe class VideoRecorder : IDisposable
{
    private const long FrameInterval = RecordingClock.PerSecond / 60;

    // Start and end messages must not be lost, so they queue until there is room.
    private readonly Queue<(Message Message, string Text)> _pending = new();
    private FrameChannel? _channel;
    private FrameCopier? _copier;
    private string? _path;
    private bool _announced;
    private int _width, _height;
    private long _due;
    private int _frames, _dropped;
    private double _total, _worst;

    public void Start(string path)
    {
        _channel ??= FrameChannel.TryOpen(FrameChannel.NameFor(Environment.ProcessId));
        if (_channel is null)
        {
            Log.Write("Not recording: the recorder is not running.");
            return;
        }

        _path = path;
        _announced = false;
        _due = 0;
        _frames = _dropped = 0;
        _total = _worst = 0;
        Log.Write($"Recording to {path}");
    }

    public void End(bool keep, long holdUntil)
    {
        if (_path is null)
            return;

        if (_announced)
        {
            _pending.Enqueue((new Message
            {
                Kind = MessageKind.End,
                Time = RecordingClock.Now,
                HoldUntil = holdUntil,
                Keep = keep ? 1 : 0,
            }, ""));
            Flush();
        }

        Log.Write($"Recording {(keep ? "finished" : "discarded")}: {_frames} frames, {_dropped} dropped, " +
                  $"copying took {(_frames > 0 ? _total / _frames : 0):0.0} ms a frame, {_worst:0.0} ms at worst.");
        _path = null;
        Release();
    }

    /// <summary>Call as each frame is about to be shown.</summary>
    public void Capture(Device9 device)
    {
        if (!Flush() && _announced)
            return;

        if (_path is null)
            return;

        long now = RecordingClock.Now;
        if (now < _due - FrameInterval / 8)
            return;

        _due = now - _due > FrameInterval ? now + FrameInterval : _due + FrameInterval;

        try
        {
            Copy(device, now);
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
        _copier?.Dispose();
        _copier = null;
    }

    public void Dispose()
    {
        End(keep: false, 0);
        _channel?.Dispose();
        _channel = null;
    }

    private void Copy(Device9 device, long now)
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
                _pending.Enqueue((new Message { Kind = MessageKind.Start, Width = _width, Height = _height }, _path!));
                _announced = true;
                if (!Flush())
                    return;
            }

            long started = Stopwatch.GetTimestamp();
            _copier ??= new FrameCopier(device, _width, _height);
            _copier.Push(backBuffer, now);

            if (!_channel!.TryReserve(out byte* pixels))
            {
                _dropped++;
                return;
            }

            if (!_copier.TryRead(pixels, out long time))
                return;

            _channel.Publish(new Message
            {
                Kind = MessageKind.Frame,
                Width = _width,
                Height = _height,
                PayloadLength = _width * _height * 4,
                Time = time,
            });

            double milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _frames++;
            _total += milliseconds;
            _worst = Math.Max(_worst, milliseconds);
        }
        finally
        {
            // Holding a back buffer reference would make the game's next Reset fail.
            Com.Release(backBuffer);
        }
    }

    /// <returns>True if nothing is left waiting.</returns>
    private bool Flush()
    {
        while (_pending.TryPeek(out var next))
        {
            if (!_channel!.TryReserve(out byte* payload))
                return false;

            var text = MemoryMarshal.AsBytes(next.Text.AsSpan());
            text.CopyTo(new Span<byte>(payload, text.Length));
            var message = next.Message;
            message.PayloadLength = text.Length;
            _channel.Publish(message);
            _pending.Dequeue();
        }

        return true;
    }
}
