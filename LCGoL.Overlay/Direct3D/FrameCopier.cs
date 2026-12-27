using Slot = LCGoL.Overlay.Direct3D.Direct3DDevice9FunctionOrdinals;

namespace LCGoL.Overlay.Direct3D;

/// <summary>
/// Reads finished frames back from the graphics card at a chosen size. Each comes out two frames after it
/// went in: by then the card has drawn it, so reading it does not make the game wait for the card.
/// </summary>
internal sealed unsafe class FrameCopier : IDisposable
{
    private const uint Format = 22; // D3DFMT_X8R8G8B8
    private const int Delay = 2;

    private readonly Device9 _device;
    private readonly nint[] _stages = new nint[Delay + 1];
    private readonly long[] _times = new long[Delay + 1];
    private readonly nint _readable;
    private long _count;

    public int Width { get; }
    public int Height { get; }

    public FrameCopier(Device9 device, int width, int height)
    {
        _device = device;
        Width = width;
        Height = height;

        var createTarget = (delegate* unmanaged[Stdcall]<nint, int, int, uint, uint, uint, int, nint*, nint, int>)Method(Slot.CreateRenderTarget);
        var createPlain = (delegate* unmanaged[Stdcall]<nint, int, int, uint, uint, nint*, nint, int>)Method(Slot.CreateOffscreenPlainSurface);

        for (int i = 0; i < _stages.Length; i++)
        {
            nint target = 0;
            Check(createTarget(_device.Pointer, width, height, Format, 0, 0, 0, &target, 0), "CreateRenderTarget");
            _stages[i] = target;
        }

        nint readable = 0;
        Check(createPlain(_device.Pointer, width, height, Format, 2 /* system memory */, &readable, 0), "CreateOffscreenPlainSurface");
        _readable = readable;
    }

    /// <summary>Takes a copy of the back buffer, scaling it, without waiting for it.</summary>
    public void Push(nint backBuffer, long time)
    {
        int stage = (int)(_count % _stages.Length);
        var stretch = (delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, uint, int>)Method(Slot.StretchRect);
        Check(stretch(_device.Pointer, backBuffer, 0, _stages[stage], 0, 2 /* linear */), "StretchRect");
        _times[stage] = time;
        _count++;
    }

    /// <summary>
    /// Writes the oldest held frame into <paramref name="pixels"/>, top row first with no gaps.
    /// False until enough frames have been pushed.
    /// </summary>
    public bool TryRead(byte* pixels, out long time)
    {
        time = 0;
        if (_count <= Delay)
            return false;

        int stage = (int)(_count % _stages.Length);
        var read = (delegate* unmanaged[Stdcall]<nint, nint, nint, int>)Method(Slot.GetRenderTargetData);
        Check(read(_device.Pointer, _stages[stage], _readable), "GetRenderTargetData");

        // D3DLOCKED_RECT: pitch, then the address of the pixels.
        nint* locked = stackalloc nint[2];
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, nint, uint, int>)Com.Method(_readable, 13))(_readable, locked, 0, 0x10), "LockRect");
        int row = Width * 4;
        for (int y = 0; y < Height; y++)
            Buffer.MemoryCopy((byte*)locked[1] + y * locked[0], pixels + (long)y * row, row, row);

        ((delegate* unmanaged[Stdcall]<nint, int>)Com.Method(_readable, 14))(_readable);
        time = _times[stage];
        return true;
    }

    public void Dispose()
    {
        foreach (var stage in _stages)
            Com.Release(stage);

        Com.Release(_readable);
    }

    private nint Method(Slot slot) => Com.Method(_device.Pointer, (int)slot);

    private static void Check(int result, string what)
    {
        if (result < 0)
            throw new InvalidOperationException($"{what} failed: 0x{result:X8}");
    }
}
