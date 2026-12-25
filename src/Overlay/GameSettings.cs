namespace LCGoL.Overlay;

/// <summary>Speedruns require VSync on and a 60Hz refresh rate, because a higher frame rate moves the player faster.</summary>
internal static class GameSettings
{
    public static bool AreValid()
    {
        nint imageBase = Native.GetModuleHandleW(0);
        return Native.TryRead<nint>(imageBase + 0x884554, out var settings)
               && settings != 0
               && Native.TryRead<int>(settings + 0x228, out var refreshRate)
               && Native.TryRead<int>(settings + 0x22C, out var presentationInterval)
               && presentationInterval == 1
               && refreshRate is 59 or 60;
    }
}
