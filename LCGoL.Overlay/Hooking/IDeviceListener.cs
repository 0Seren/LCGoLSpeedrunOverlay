using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Hooking;

/// <summary>Told about the game's Direct3D calls, on the game's render thread.</summary>
internal interface IDeviceListener
{
    void OnEndScene(Device9 device);

    /// <summary>A finished frame is about to be shown.</summary>
    void OnPresent();

    /// <summary>Everything held in video memory must be released here, or the reset fails.</summary>
    void OnBeforeReset();

    void OnError(Exception error);
}
