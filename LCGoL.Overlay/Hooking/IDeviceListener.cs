using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Hooking;

/// <summary>Told about the game's Direct3D calls, on the game's render thread.</summary>
internal interface IDeviceListener
{
    void OnEndScene(Device9 device);

    /// <summary>A finished frame is about to be shown.</summary>
    void OnPresent();

    /// <summary>
    /// The game has lost the screen, as when it is tabbed out of. Nothing can be drawn until <see cref="OnScreenBack"/>.
    /// May be called more than once.
    /// </summary>
    void OnDeviceLost();

    /// <summary>Everything held in video memory must be released here, or the reset fails.</summary>
    void OnBeforeReset();

    /// <summary>
    /// The device can be drawn on: it has been reset, or a frame was shown. The second is how a new device is noticed,
    /// which the game makes when it cannot reset the one it has. Called on every frame.
    /// </summary>
    void OnScreenBack();

    void OnError(Exception error);
}
