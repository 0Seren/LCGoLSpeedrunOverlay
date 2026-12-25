namespace LCGoL.Overlay.Direct3D;

internal static unsafe class Surface9
{
    private const int GetDescSlot = 12;

    public static bool TryGetSize(nint surface, out int width, out int height)
    {
        // D3DSURFACE_DESC is 8 32-bit fields, ending with width and height.
        uint* description = stackalloc uint[8];
        int hr = ((delegate* unmanaged[Stdcall]<nint, uint*, int>)Com.Method(surface, GetDescSlot))(surface, description);
        width = hr >= 0 ? (int)description[6] : 0;
        height = hr >= 0 ? (int)description[7] : 0;
        return hr >= 0;
    }
}
