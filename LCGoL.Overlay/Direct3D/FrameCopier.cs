using Slot = LCGoL.Overlay.Direct3D.Direct3DDevice9FunctionOrdinals;

namespace LCGoL.Overlay.Direct3D;

/// <summary>A frame that has arrived in system memory. Valid until its buffer is released.</summary>
internal readonly record struct LockedFrame(int Buffer, nint Pixels, int Pitch, long Time);

/// <summary>
/// Reads frames back from the graphics card without waiting for it, as OBS does: the copy is asked for, and
/// the result is only touched once the card says it has finished. Several are under way at once.
/// Everything here is for the render thread.
/// </summary>
internal sealed unsafe class FrameCopier : IDisposable
{
    private const uint Format = 22; // D3DFMT_X8R8G8B8
    private const int EventQuery = 8;
    private const int Buffers = 6;

    private enum Stage
    {
        Free,
        Copying, // the card is working on it
        Locked,  // handed out
    }

    private struct Entry
    {
        public nint Scaled, Readable, Finished;
        public Stage Stage;
        public long Time;
    }

    private readonly Device9 _device;
    private readonly Entry[] _entries = new Entry[Buffers];
    private int _next, _oldest;

    public int Width { get; }
    public int Height { get; }

    public FrameCopier(Device9 device, int width, int height)
    {
        _device = device;
        Width = width;
        Height = height;

        var createTarget = (delegate* unmanaged[Stdcall]<nint, int, int, uint, uint, uint, int, nint*, nint, int>)Method(Slot.CreateRenderTarget);
        var createPlain = (delegate* unmanaged[Stdcall]<nint, int, int, uint, uint, nint*, nint, int>)Method(Slot.CreateOffscreenPlainSurface);
        var createQuery = (delegate* unmanaged[Stdcall]<nint, int, nint*, int>)Method(Slot.CreateQuery);

        try
        {
            for (int i = 0; i < Buffers; i++)
            {
                nint scaled = 0, readable = 0, finished = 0;
                Check(createTarget(_device.Pointer, width, height, Format, 0, 0, 0, &scaled, 0), "CreateRenderTarget");
                _entries[i].Scaled = scaled;
                Check(createPlain(_device.Pointer, width, height, Format, 2 /* system memory */, &readable, 0), "CreateOffscreenPlainSurface");
                _entries[i].Readable = readable;
                Check(createQuery(_device.Pointer, EventQuery, &finished), "CreateQuery");
                _entries[i].Finished = finished;
            }
        }
        catch
        {
            // Any render target left behind would make the game's next Reset fail.
            Dispose();
            throw;
        }
    }

    /// <summary>Asks for a copy of the back buffer, scaled. False if every buffer is still in use.</summary>
    public bool TryBegin(nint backBuffer, long time)
    {
        ref var entry = ref _entries[_next];
        if (entry.Stage != Stage.Free)
            return false;

        var stretch = (delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, uint, int>)Method(Slot.StretchRect);
        Check(stretch(_device.Pointer, backBuffer, 0, entry.Scaled, 0, 2 /* linear */), "StretchRect");
        var read = (delegate* unmanaged[Stdcall]<nint, nint, nint, int>)Method(Slot.GetRenderTargetData);
        Check(read(_device.Pointer, entry.Scaled, entry.Readable), "GetRenderTargetData");

        // D3DISSUE_END: the query answers once everything before this point is done.
        Check(((delegate* unmanaged[Stdcall]<nint, uint, int>)Com.Method(entry.Finished, 6))(entry.Finished, 1), "Issue");

        entry.Stage = Stage.Copying;
        entry.Time = time;
        _next = (_next + 1) % Buffers;
        return true;
    }

    /// <summary>The oldest frame that has arrived, if any. Never waits.</summary>
    public bool TryTake(out LockedFrame frame)
    {
        frame = default;
        ref var entry = ref _entries[_oldest];
        if (entry.Stage != Stage.Copying
            || ((delegate* unmanaged[Stdcall]<nint, void*, uint, uint, int>)Com.Method(entry.Finished, 7))(entry.Finished, null, 0, 0) != 0)
        {
            return false;
        }

        // D3DLOCKED_RECT: pitch, then the address of the pixels.
        nint* locked = stackalloc nint[2];
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, nint, uint, int>)Com.Method(entry.Readable, 13))(
            entry.Readable, locked, 0, 0x10 /* read only */), "LockRect");

        entry.Stage = Stage.Locked;
        frame = new(_oldest, locked[1], (int)locked[0], entry.Time);
        _oldest = (_oldest + 1) % Buffers;
        return true;
    }

    public void Release(int buffer)
    {
        ref var entry = ref _entries[buffer];
        ((delegate* unmanaged[Stdcall]<nint, int>)Com.Method(entry.Readable, 14))(entry.Readable);
        entry.Stage = Stage.Free;
    }

    public void Dispose()
    {
        for (int i = 0; i < Buffers; i++)
        {
            if (_entries[i].Stage == Stage.Locked)
                Release(i);

            Com.Release(_entries[i].Finished);
            Com.Release(_entries[i].Readable);
            Com.Release(_entries[i].Scaled);
        }
    }

    private nint Method(Slot slot) => Com.Method(_device.Pointer, (int)slot);

    private static void Check(int result, string what)
    {
        if (result < 0)
            throw new Direct3DException(what, result);
    }
}

internal sealed class Direct3DException(string what, int result) : Exception($"{what} failed: 0x{result:X8}")
{
    /// <summary>The game has lost the screen, as when it is tabbed out of. It resets the device on its return.</summary>
    public bool IsDeviceLost => IsLost(result);

    public static bool IsLost(int result) => (uint)result is 0x88760868 or 0x88760869; // D3DERR_DEVICELOST, D3DERR_DEVICENOTRESET
}
