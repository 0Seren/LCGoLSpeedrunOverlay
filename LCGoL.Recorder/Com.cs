using System.Runtime.InteropServices;

namespace LCGoL.Recorder;

/// <summary>Calls on COM objects through their vtables, as the overlay does for Direct3D.</summary>
internal static unsafe class Com
{
    public static nint Method(nint comObject, int slot) => (*(nint**)comObject)[slot];

    public static void Release(ref nint comObject)
    {
        if (comObject != 0)
            ((delegate* unmanaged<nint, uint>)Method(comObject, 2))(comObject);

        comObject = 0;
    }

    public static void Check(int result, string what)
    {
        if (result < 0)
            throw new COMException($"{what} failed: 0x{result:X8}", result);
    }
}
