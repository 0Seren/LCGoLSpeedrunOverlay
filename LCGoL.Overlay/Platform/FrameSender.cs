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
    private readonly record struct Item(Message Message, string Text, LockedFrame Frame);

    private readonly FrameChannel _channel;
    private readonly BlockingCollection<Item> _items = new();
    private readonly ConcurrentQueue<int> _done = new();
    private readonly Thread _thread;
    private int _framesWaiting;

    public FrameSender(FrameChannel channel)
    {
        _channel = channel;
        _thread = new Thread(Run) { IsBackground = true, Name = "LCGoL frame sender" };
        _thread.Start();
    }

    /// <summary>Since the last <see cref="TakeStatistics"/>.</summary>
    private int _sent, _dropped;
    private double _copying;

    /// <summary>A start or end message, which is never dropped.</summary>
    public void Send(in Message message, string text = "") => _items.Add(new(message, text, default));

    /// <summary>The frame's buffer comes back through <see cref="TryTakeDone"/>.</summary>
    public void SendFrame(int width, int height, LockedFrame frame)
    {
        Interlocked.Increment(ref _framesWaiting);
        _items.Add(new(new Message { Kind = MessageKind.Frame, Width = width, Height = height, Time = frame.Time }, "", frame));
    }

    public bool TryTakeDone(out int buffer) => _done.TryDequeue(out buffer);

    /// <summary>Waits until no frame's memory is being read, which must be so before it is released.</summary>
    public void FinishFrames() => SpinWait.SpinUntil(() => Volatile.Read(ref _framesWaiting) == 0, 500);

    public (int Sent, int Dropped, double CopyMilliseconds) TakeStatistics()
    {
        var result = (_sent, _dropped, _sent > 0 ? _copying / _sent : 0);
        (_sent, _dropped, _copying) = (0, 0, 0);
        return result;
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
                    CopyFrame(item);
                else
                    SendControl(item);
            }
            catch (Exception e)
            {
                Log.Write($"Recording: {e.Message}");
            }
            finally
            {
                if (item.Message.Kind == MessageKind.Frame)
                {
                    _done.Enqueue(item.Frame.Buffer);
                    Interlocked.Decrement(ref _framesWaiting);
                }
            }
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
        var waited = Stopwatch.StartNew();
        while (!_channel.TryReserve(out payload))
        {
            // The recorder may be finishing a file. One that has gone never makes room.
            if (waited.Elapsed > TimeSpan.FromSeconds(10))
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
