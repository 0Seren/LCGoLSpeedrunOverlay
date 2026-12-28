using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace LCGoL.Core.Recording;

public enum MessageKind
{
    /// <summary>
    /// A recording begins. The payload is the file path in UTF-16, and <see cref="Message.HoldUntil"/> the
    /// latest it may go on until.
    /// </summary>
    Start = 1,

    /// <summary>One picture, 32-bit BGRX, top row first, with no gaps between rows.</summary>
    Frame,

    /// <summary>The recording is over, to be kept or thrown away.</summary>
    End,

    /// <summary>The level was finished: how to file the video. Sent before its end.</summary>
    Result,

    /// <summary>
    /// A recording is likely soon: create what it needs now. The fields and payload are those of <see cref="Start"/>.
    /// </summary>
    Prepare,
}

[StructLayout(LayoutKind.Sequential)]
public struct Message
{
    public MessageKind Kind;
    public int Width;
    public int Height;
    public int PayloadLength;

    /// <summary>When it happened, on <see cref="RecordingClock"/>.</summary>
    public long Time;

    /// <summary>How long to hold the last picture until, at most.</summary>
    public long HoldUntil;

    public int Keep;

    // For MessageKind.Result.
    public int Level;
    public int Players;
    public int Valid;
    public long ResultMilliseconds;
    public long FolderLimit;
}

/// <summary>
/// An ordered queue in shared memory from the game to the recorder, with one writer and one reader. The
/// recorder creates it; if it is not there, nothing records. A writer never waits: it is told there is no room.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed unsafe class FrameChannel : IDisposable
{
    public const int LargestPayload = 1920 * 1080 * 4;
    private const int HeaderSize = 64;
    private const int SlotHeaderSize = 128;
    private const int Magic = 0x4C434731; // "LCG1"

    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private readonly byte* _start;
    private readonly int _slots;
    private readonly int _payloadSize;

    private FrameChannel(MemoryMappedFile file, int slots, int payloadSize)
    {
        _file = file;
        _slots = slots;
        _payloadSize = payloadSize;
        try
        {
            _view = file.CreateViewAccessor(0, Size(slots, payloadSize));
        }
        catch
        {
            file.Dispose();
            throw;
        }

        byte* start = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref start);
        _start = start;
    }

    private ref long Written => ref *(long*)(_start + 8);
    private ref long Read => ref *(long*)(_start + 16);
    private ref int ReaderProcess => ref *(int*)(_start + 24);

    /// <summary>False once the reader's process has ended, however it ended. Too slow to ask on every frame.</summary>
    public bool ReaderIsRunning
    {
        get
        {
            try
            {
                using var reader = Process.GetProcessById(ReaderProcess);
                return !reader.HasExited;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }

    public static string NameFor(int gameProcessId) => $"LCGoLRecorder-{gameProcessId}";

    /// <summary>For the reader. Anything left unread by an earlier reader is dropped.</summary>
    public static FrameChannel Create(string name, int slots = 4, int payloadSize = LargestPayload)
    {
        var file = MemoryMappedFile.CreateOrOpen(name, Size(slots, payloadSize));
        var channel = new FrameChannel(file, slots, payloadSize);
        *(int*)channel._start = Magic;
        channel.ReaderProcess = Environment.ProcessId;
        Volatile.Write(ref channel.Read, Volatile.Read(ref channel.Written));
        return channel;
    }

    /// <summary>For the writer. Null if no reader has made the channel, or it has gone since.</summary>
    /// <exception cref="IOException">There is no room to map it, which a 32-bit process can run out of.</exception>
    public static FrameChannel? TryOpen(string name, int slots = 4, int payloadSize = LargestPayload)
    {
        try
        {
            var channel = new FrameChannel(MemoryMappedFile.OpenExisting(name), slots, payloadSize);
            if (channel.ReaderIsRunning)
                return channel;

            channel.Dispose();
            return null;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Room for the next message's payload. Fill it, then call <see cref="Publish"/>.</summary>
    public bool TryReserve(out byte* payload)
    {
        long written = Written;
        bool room = written - Volatile.Read(ref Read) < _slots;
        payload = room ? Slot(written) + SlotHeaderSize : null;
        return room;
    }

    public void Publish(in Message message)
    {
        long written = Written;
        *(Message*)Slot(written) = message;
        Volatile.Write(ref Written, written + 1);
    }

    /// <summary>The oldest unread message. It and its payload are valid until <see cref="Advance"/>.</summary>
    public bool TryPeek(out Message message, out byte* payload)
    {
        long read = Read;
        if (read >= Volatile.Read(ref Written))
        {
            message = default;
            payload = null;
            return false;
        }

        byte* slot = Slot(read);
        message = *(Message*)slot;
        message.PayloadLength = Math.Clamp(message.PayloadLength, 0, _payloadSize);
        payload = slot + SlotHeaderSize;
        return true;
    }

    public void Advance() => Volatile.Write(ref Read, Read + 1);

    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _file.Dispose();
    }

    private static long Size(int slots, int payloadSize) => HeaderSize + (long)slots * (SlotHeaderSize + payloadSize);

    private byte* Slot(long index) => _start + HeaderSize + (index % _slots) * (SlotHeaderSize + _payloadSize);
}
