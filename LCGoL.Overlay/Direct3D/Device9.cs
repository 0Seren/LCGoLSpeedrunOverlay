using System.Runtime.InteropServices;
using Slot = LCGoL.Overlay.Direct3D.Direct3DDevice9FunctionOrdinals;

namespace LCGoL.Overlay.Direct3D;

[StructLayout(LayoutKind.Sequential)]
internal struct Rectangle(int left, int top, int right, int bottom)
{
    public int Left = left;
    public int Top = top;
    public int Right = right;
    public int Bottom = bottom;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Viewport
{
    public uint X, Y, Width, Height;
    public float MinZ, MaxZ;
}

/// <summary>The IDirect3DDevice9 calls the overlay makes. Does not own the device.</summary>
internal readonly unsafe struct Device9(nint pointer)
{
    public nint Pointer { get; } = pointer;

    private nint Method(Slot slot) => Com.Method(Pointer, (int)slot);

    /// <summary>The device's own swap chain. The caller must release it.</summary>
    public bool TryGetSwapChain(out nint swapChain)
    {
        nint result = 0;
        int hr = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Method(Slot.GetSwapChain))(Pointer, 0, &result);
        swapChain = result;
        return hr >= 0;
    }

    /// <summary>The caller must release the surface.</summary>
    public bool TryGetBackBuffer(out nint surface)
    {
        nint result = 0;
        int hr = ((delegate* unmanaged[Stdcall]<nint, uint, uint, uint, nint*, int>)Method(Slot.GetBackBuffer))(Pointer, 0, 0, 0, &result);
        surface = result;
        return hr >= 0;
    }

    /// <summary>The caller must release the surface.</summary>
    public bool TryGetRenderTarget(out nint surface)
    {
        nint result = 0;
        int hr = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Method(Slot.GetRenderTarget))(Pointer, 0, &result);
        surface = result;
        return hr >= 0;
    }

    /// <summary>Also resets the viewport to the whole surface.</summary>
    public bool SetRenderTarget(nint surface) =>
        ((delegate* unmanaged[Stdcall]<nint, uint, nint, int>)Method(Slot.SetRenderTarget))(Pointer, 0, surface) >= 0;

    public Viewport GetViewport()
    {
        Viewport viewport = default;
        ((delegate* unmanaged[Stdcall]<nint, Viewport*, int>)Method(Slot.GetViewport))(Pointer, &viewport);
        return viewport;
    }

    public void SetViewport(Viewport viewport) =>
        ((delegate* unmanaged[Stdcall]<nint, Viewport*, int>)Method(Slot.SetViewport))(Pointer, &viewport);

    public void ColorFill(nint surface, Rectangle area, uint color) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, Rectangle*, uint, int>)Method(Slot.ColorFill))(Pointer, surface, &area, color);
}
