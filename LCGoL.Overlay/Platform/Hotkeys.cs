using System.Runtime.InteropServices;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// Notices key presses while the game is in front. The keys are only looked at, so the game still gets them.
/// </summary>
internal sealed partial class Hotkeys(params int[] keys)
{
    public const int F6 = 0x75;
    public const int F7 = 0x76;
    public const int F8 = 0x77;
    public const int F9 = 0x78;

    private readonly bool[] _down = new bool[keys.Length];

    /// <summary>The key that has just gone down, or zero.</summary>
    public int Pressed()
    {
        int pressed = 0;
        bool inFront = GameIsInFront();
        for (int i = 0; i < keys.Length; i++)
        {
            bool down = GetAsyncKeyState(keys[i]) < 0;
            if (down && !_down[i] && inFront)
                pressed = keys[i];
            _down[i] = down;
        }

        return pressed;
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
