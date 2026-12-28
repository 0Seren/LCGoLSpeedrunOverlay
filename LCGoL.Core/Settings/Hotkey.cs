namespace LCGoL.Core.Settings;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
}

/// <summary>A key, by its Windows virtual key code, and what must be held with it. Written like "Ctrl+F6".</summary>
public readonly record struct Hotkey(int Key, HotkeyModifiers Modifiers)
{
    /// <summary>For something that has no key.</summary>
    public static readonly Hotkey None = default;

    // Leaves out the keys menus and the game's own controls need, such as the arrows, Enter and Escape.
    private static readonly Dictionary<int, string> Names = CreateNames();

    public static bool IsSupported(int key) => Names.ContainsKey(key);

    /// <summary>Empty text means no key.</summary>
    /// <returns>False if the text names no key we know.</returns>
    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = None;
        if (string.IsNullOrWhiteSpace(text))
            return true;

        var parts = text!.Split('+');
        var modifiers = HotkeyModifiers.None;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (!Enum.TryParse(parts[i].Trim(), true, out HotkeyModifiers modifier) || modifier == HotkeyModifiers.None)
                return false;

            modifiers |= modifier;
        }

        var name = parts[parts.Length - 1].Trim();
        foreach (var known in Names)
        {
            if (string.Equals(known.Value, name, StringComparison.OrdinalIgnoreCase))
            {
                hotkey = new Hotkey(known.Key, modifiers);
                return true;
            }
        }

        return false;
    }

    public override string ToString()
    {
        if (!Names.TryGetValue(Key, out var name))
            return "";

        return (Modifiers.HasFlag(HotkeyModifiers.Ctrl) ? "Ctrl+" : "")
            + (Modifiers.HasFlag(HotkeyModifiers.Alt) ? "Alt+" : "")
            + (Modifiers.HasFlag(HotkeyModifiers.Shift) ? "Shift+" : "")
            + name;
    }

    private static Dictionary<int, string> CreateNames()
    {
        var names = new Dictionary<int, string>
        {
            [0x13] = "Pause",
            [0x21] = "PageUp",
            [0x22] = "PageDown",
            [0x23] = "End",
            [0x24] = "Home",
            [0x2D] = "Insert",
            [0x2E] = "Delete",
            [0x6A] = "NumPadMultiply",
            [0x6B] = "NumPadAdd",
            [0x6D] = "NumPadSubtract",
            [0x6E] = "NumPadDecimal",
            [0x6F] = "NumPadDivide",
            [0x91] = "ScrollLock",
        };
        for (int i = 0; i < 10; i++)
        {
            names['0' + i] = i.ToString();
            names[0x60 + i] = $"NumPad{i}";
        }

        for (char letter = 'A'; letter <= 'Z'; letter++)
            names[letter] = letter.ToString();

        for (int i = 1; i <= 24; i++)
            names[0x6F + i] = $"F{i}";

        return names;
    }
}
