using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using LCGoL.Core.Recording;
using LCGoL.Overlay.Diagnostics;
using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// Sends messages to the recorder, in order, from its own thread, so that neither the copying of pictures
/// nor a busy recorder holds up the game. It is the channel's only writer.
/// </summary>
internal sealed unsafe class FrameSender : IDisposable
{
    private readonly record struct Item(Message Message, string Text, LockedFrame Frame, int Batch = 0);

    private readonly FrameChannel _channel;
    private readonly BlockingCollection<Item> _items = new();
    private readonly ConcurrentQueue<int> _done = new();
    private readonly Thread _thread;

    // Held while a frame's memory is read, and to call off the frames still waiting.
    private readonly Lock _frames = new();
    private int _batch;

    public FrameSender(FrameChannel channel)
    {
        _channel = channel;
        _thread = new Thread(Run) { IsBackground = true, Name = "LCGoL frame sender" };
        _thread.Start();
    }

    // Since the last TakeStatistics.
    private int _sent, _dropped;
    private double _copying;

    /// <summary>False once the recorder's process has ended.</summary>
    public bool IsConnected => _channel.ReaderIsRunning;

    /// <summary>A start or end message, which is never dropped.</summary>
    public void Send(in Message message, string text = "") => _items.Add(new(message, text, default));

    /// <summary>The frame's buffer comes back through <see cref="TryTakeDone"/>.</summary>
    public void SendFrame(int width, int height, LockedFrame frame)
    {
        var message = new Message { Kind = MessageKind.Frame, Width = width, Height = height, Time = frame.Time };
        _items.Add(new(message, "", frame, _batch));
    }

    public bool TryTakeDone(out int buffer) => _done.TryDequeue(out buffer);

    /// <summary>
    /// Calls off every frame not yet copied. Once this returns, no frame's memory will be touched, so it can be
    /// released. It waits for one copy at most, however far behind the recorder is.
    /// </summary>
    public void CancelFrames()
    {
        lock (_frames)
        {
            _batch++;
            _done.Clear(); // Their buffers are about to go.
        }
    }

    public (int Sent, int Dropped, double CopyMilliseconds) TakeStatistics()
    {
        lock (_frames)
        {
            var result = (_sent, _dropped, _sent > 0 ? _copying / _sent : 0);
            (_sent, _dropped, _copying) = (0, 0, 0);
            return result;
        }
    }

    public void Dispose()
    {
        _items.CompleteAdding();
        if (_thread.Join(500))
            _channel.Dispose();
    }

    private void Run()
    {
        foreach (var item in _items.GetConsumingEnumerable())
        {
            try
            {
                if (item.Message.Kind == MessageKind.Frame)
                    SendFrame(item);
                else
                    SendControl(item);
            }
            catch (Exception e)
            {
                Log.Write($"Recording: {e.Message}");
            }
        }
    }

    private void SendFrame(in Item item)
    {
        lock (_frames)
        {
            if (item.Batch != _batch)
                return; // Called off, and its memory may be gone.

            CopyFrame(item);
            _done.Enqueue(item.Frame.Buffer);
        }
    }

    private void CopyFrame(in Item item)
    {
        if (!_channel.TryReserve(out byte* pixels))
        {
            _dropped++;
            return;
        }

        long started = Stopwatch.GetTimestamp();
        var message = item.Message;
        int row = message.Width * 4;
        for (int y = 0; y < message.Height; y++)
            Buffer.MemoryCopy((byte*)item.Frame.Pixels + (long)y * item.Frame.Pitch, pixels + (long)y * row, row, row);

        message.PayloadLength = row * message.Height;
        _channel.Publish(message);
        _copying += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        _sent++;
    }

    private void SendControl(in Item item)
    {
        byte* payload;
        for (int waits = 1; !_channel.TryReserve(out payload); waits++)
        {
            // The recorder may be finishing a file. One that has gone never makes room.
            if (waits % 50 == 0 && !IsConnected)
                return;

            Thread.Sleep(2);
        }

        var text = MemoryMarshal.AsBytes(item.Text.AsSpan());
        text.CopyTo(new Span<byte>(payload, text.Length));
        var message = item.Message;
        message.PayloadLength = text.Length;
        _channel.Publish(message);
    }
}
