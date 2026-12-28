using System.Runtime.InteropServices;
using LCGoL.Core.Settings;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// Notices key presses while the game is in front. The keys are only looked at, so the game still gets them.
/// </summary>
internal sealed partial class Hotkeys
{
    private readonly HotkeyWatcher _watcher = new(key => GetAsyncKeyState(key) < 0);

    public void Bind(OverlaySettings settings) => _watcher.Bind(settings);

    /// <summary>What the key that has just gone down is for, if it is one of ours.</summary>
    public HotkeyAction? Pressed()
    {
        var pressed = _watcher.Pressed();
        return pressed is not null && GameIsInFront() ? pressed : null;
    }

    private static bool GameIsInFront()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int process);
        return process == Environment.ProcessId;
    }

    [LibraryImport("user32")]
    private static partial short GetAsyncKeyState(int key);

    [LibraryImport("user32")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32")]
    private static partial int GetWindowThreadProcessId(nint window, out int processId);
}
