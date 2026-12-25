using System.Runtime.InteropServices;

namespace LCGoL.Overlay.SmokeTest;

/// <summary>The overlay DLL, loaded into this process. Native AOT libraries cannot be unloaded.</summary>
internal sealed unsafe class OverlayLibrary : IDisposable
{
    private readonly delegate* unmanaged[Stdcall]<nint, uint> _start;
    private readonly delegate* unmanaged[Stdcall]<nint, uint> _stop;

    public OverlayLibrary(string path)
    {
        nint library = NativeLibrary.Load(path);
        _start = (delegate* unmanaged[Stdcall]<nint, uint>)NativeLibrary.GetExport(library, "LCGoL_Start");
        _stop = (delegate* unmanaged[Stdcall]<nint, uint>)NativeLibrary.GetExport(library, "LCGoL_Stop");
    }

    public bool Start() => _start(0) == 0;

    public void Stop() => _stop(0);

    public void Dispose() => Stop();
}
