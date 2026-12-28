using System.Collections.Concurrent;
using LCGoL.Core.Recording;

namespace LCGoL.Recorder;

/// <summary>
/// Takes messages out of the channel as fast as they come, on its own thread. The channel holds only a few
/// pictures, and creating a file takes long enough for the game to fill it.
/// </summary>
internal sealed unsafe class Inbox : IDisposable
{
    public readonly record struct Item(Message Message, byte[] Payload);

    // About a second and a half of pictures. Past that the game drops frames instead.
    private const int Capacity = 90;
    private const int Spares = 16;

    private readonly FrameChannel _channel;
    private readonly BlockingCollection<Item> _items = new(Capacity);
    private readonly ConcurrentBag<byte[]> _spare = [];
    private readonly CancellationTokenSource _closing = new();
    private readonly Thread _thread;

    public Inbox(FrameChannel channel)
    {
        _channel = channel;
        _thread = new Thread(Run) { IsBackground = true, Name = "Inbox" };
        _thread.Start();
    }

    public bool TryTake(out Item item, TimeSpan wait) => _items.TryTake(out item, wait);

    /// <summary>Call when done with an item, so its memory is used again.</summary>
    public void Recycle(in Item item)
    {
        if (_spare.Count < Spares)
            _spare.Add(item.Payload);
    }

    public void Dispose()
    {
        _closing.Cancel();
        _thread.Join();
        _items.Dispose();
        _closing.Dispose();
    }

    private void Run()
    {
        try
        {
            while (!_closing.IsCancellationRequested)
            {
                if (!_channel.TryPeek(out var message, out byte* payload))
                {
                    Thread.Sleep(2);
                    continue;
                }

                // Pictures in one recording are all the same size, so a spare one usually fits.
                if (!_spare.TryTake(out var copy) || copy.Length < message.PayloadLength)
                    copy = new byte[message.PayloadLength];

                new ReadOnlySpan<byte>(payload, message.PayloadLength).CopyTo(copy);
                _channel.Advance();
                _items.Add(new(message, copy), _closing.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
