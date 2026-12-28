using System.Diagnostics;
using LCGoL.Core.Leaderboards;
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
    private FrameSender? _sender;
    private FrameCopier? _copier;
    private string? _path;
    private bool _announced;
    private int _width, _height, _maxHeight;
    private FramePacer _pacer = new();

    private long _latestEnd;

    // Set once the level is finished: from then on its video is kept, whatever happens.
    private long? _finishedUntil;

    // Time taken on the game's render thread.
    private int _frames, _skipped;
    private double _total, _worst;

    /// <summary>True if there is a recorder to send to. Do not call while recording.</summary>
    public bool Connect()
    {
        if (_sender is { IsConnected: false })
        {
            Log.Write("The recorder is no longer running.");
            Release();
            _sender.Dispose();
            _sender = null;
        }

        try
        {
            if (_sender is null && FrameChannel.TryOpen(FrameChannel.NameFor(Environment.ProcessId)) is { } channel)
                _sender = new FrameSender(channel);
        }
        catch (Exception e)
        {
            Log.Write($"Could not reach the recorder: {e.Message}");
        }

        return _sender is not null;
    }

    /// <summary>
    /// Creates what the next recording needs, here and in the recorder. Call while the game is loading, so that
    /// none of it happens as the level starts.
    /// </summary>
    public void Prepare(string path, int maxHeight, Device9 device)
    {
        if (_path is not null || !Connect() || !device.TryGetBackBuffer(out nint backBuffer))
            return;

        try
        {
            if (!TrySize(backBuffer, maxHeight, out int width, out int height))
                return;

            CreateCopier(device, width, height);
            _sender!.Send(new Message { Kind = MessageKind.Prepare, Width = width, Height = height }, path);
        }
        catch (Exception e)
        {
            Log.Write($"Could not get ready to record: {e.Message}");
        }
        finally
        {
            Com.Release(backBuffer);
        }
    }

    private static bool TrySize(nint backBuffer, int maxHeight, out int width, out int height)
    {
        if (!Surface9.TryGetSize(backBuffer, out width, out height))
            return false;

        double scale = Math.Min(1, Math.Min(maxHeight * 16.0 / 9 / width, (double)maxHeight / height));
        width = (int)(width * scale) & ~1;
        height = (int)(height * scale) & ~1;
        return true;
    }

    private void CreateCopier(Device9 device, int width, int height)
    {
        if (_copier is not null && (_copier.Width != width || _copier.Height != height))
            Release();

        _copier ??= new FrameCopier(device, width, height);
    }

    public void Start(string path, int maxHeight, TimeSpan longest)
    {
        if (!Connect())
        {
            Log.Write("Not recording: the recorder is not running.");
            return;
        }

        _maxHeight = maxHeight;
        _latestEnd = RecordingClock.Now + (long)(longest.TotalSeconds * RecordingClock.PerSecond);
        _sender!.TakeStatistics();
        _path = path;
        _announced = false;
        _finishedUntil = null;
        _pacer = new();
        _frames = _skipped = 0;
        _total = _worst = 0;
        Log.Write($"Recording to {path}");
    }

    /// <summary>The level was completed: tells the recorder how to file the video.</summary>
    public void Finished(RunRecord run, int players, long holdUntil, long folderLimit)
    {
        if (_path is null || !_announced)
            return;

        _finishedUntil = holdUntil;
        _sender!.Send(new Message
        {
            Kind = MessageKind.Result,
            Level = (int)run.Level,
            Players = players,
            Valid = run.IsValid ? 1 : 0,
            ResultMilliseconds = run.TimeMilliseconds,
            HoldUntil = holdUntil,
            FolderLimit = folderLimit,
        });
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
            if (_pacer.Take(now))
                Begin(device, now);

            double milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _frames++;
            _total += milliseconds;
            _worst = Math.Max(_worst, milliseconds);
        }
        catch (Direct3DException e) when (e.IsDeviceLost)
        {
            _skipped++; // The last picture is held until the game is back.
        }
        catch (Exception e)
        {
            Log.Write($"Recording stopped: {e.Message}");
            EndEarly();
        }
    }

    private void EndEarly() => End(_finishedUntil is not null, _finishedUntil ?? 0);

    /// <summary>Releases video memory, which a device reset requires. It is recreated when next needed.</summary>
    public void Release()
    {
        if (_copier is null)
            return;

        _sender?.CancelFrames();
        _copier.Dispose();
        _copier = null;
    }

    public void Dispose()
    {
        EndEarly();
        Release();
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
                if (!TrySize(backBuffer, _maxHeight, out _width, out _height))
                    return;

                _sender!.Send(new Message
                {
                    Kind = MessageKind.Start,
                    Width = _width,
                    Height = _height,
                    HoldUntil = _latestEnd,
                }, _path!);
                _announced = true;
            }

            CreateCopier(device, _width, _height);
            if (!_copier!.TryBegin(backBuffer, now))
                _skipped++;
        }
        finally
        {
            // Holding a back buffer reference would make the game's next Reset fail.
            Com.Release(backBuffer);
        }
    }
}
