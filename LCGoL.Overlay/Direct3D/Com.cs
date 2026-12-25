namespace LCGoL.Overlay.Direct3D;

/// <summary>The parts of COM shared by every Direct3D object.</summary>
internal static unsafe class Com
{
    private const int ReleaseSlot = 2;

    /// <summary>The address of the function in a vtable slot.</summary>
    public static nint Method(nint comObject, int slot) => (*(nint**)comObject)[slot];

    public static void Release(nint comObject)
    {
        if (comObject != 0)
            ((delegate* unmanaged[Stdcall]<nint, uint>)Method(comObject, ReleaseSlot))(comObject);
    }
}
