namespace LCGoL.Core.Settings;

/// <summary>Works out which hotkey has just been pressed.</summary>
/// <param name="isDown">Whether a virtual key is down now.</param>
public sealed class HotkeyWatcher(Func<int, bool> isDown)
{
    private const int Shift = 0x10, Ctrl = 0x11, Alt = 0x12;

    private (HotkeyAction Action, Hotkey Hotkey)[] _bindings = [];
    private bool[] _wasDown = [];

    public void Bind(OverlaySettings settings)
    {
        _bindings = [.. Enum.GetValues<HotkeyAction>()
            .Select(action => (action, Hotkey: Hotkey.TryParse(settings.KeyFor(action), out var hotkey) ? hotkey : Hotkey.None))
            .Where(binding => binding.Hotkey != Hotkey.None)];

        // A key that is already held was not pressed for its new use.
        _wasDown = [.. _bindings.Select(_ => true)];
    }

    /// <summary>Call on every frame, so that a key held since before is not taken for a press.</summary>
    public HotkeyAction? Pressed()
    {
        HotkeyAction? pressed = null;
        int mostHeld = -1;
        for (int i = 0; i < _bindings.Length; i++)
        {
            var (action, hotkey) = _bindings[i];
            bool down = isDown(hotkey.Key);
            bool justPressed = down && !_wasDown[i];
            _wasDown[i] = down;

            // Holding more than is asked for is fine, as Shift may be in use in the game. If F6 and
            // Ctrl+F6 do different things, the one that asks for more wins.
            int held = Held(hotkey.Modifiers);
            if (justPressed && held > mostHeld)
            {
                pressed = action;
                mostHeld = held;
            }
        }

        return pressed;
    }

    /// <summary>How many of the modifiers are asked for, or -1 if one of them is not held.</summary>
    private int Held(HotkeyModifiers modifiers)
    {
        int count = 0;
        foreach (var (modifier, key) in ((HotkeyModifiers, int)[])
                 [(HotkeyModifiers.Ctrl, Ctrl), (HotkeyModifiers.Alt, Alt), (HotkeyModifiers.Shift, Shift)])
        {
            if (!modifiers.HasFlag(modifier))
                continue;

            if (!isDown(key))
                return -1;

            count++;
        }

        return count;
    }
}
