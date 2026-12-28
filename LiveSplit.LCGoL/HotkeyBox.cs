using LCGoL.Core.Settings;

namespace LiveSplit.LCGoL;

/// <summary>A box that takes the next key pressed in it as a hotkey. Backspace clears it.</summary>
internal sealed class HotkeyBox : TextBox
{
    public HotkeyBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;
        TextAlign = HorizontalAlignment.Center;
        ShortcutsEnabled = false;
    }

    /// <summary>The runner has chosen a key, or none.</summary>
    public event EventHandler? Chosen;

    public string Hotkey
    {
        get => Text;
        set => Text = value;
    }

    // Before the dialog can act on the key, as it would on Alt+letter.
    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (key == Keys.Back)
        {
            Choose("");
            return true;
        }

        if (!global::LCGoL.Core.Settings.Hotkey.IsSupported((int)key))
            return base.ProcessCmdKey(ref message, keyData);

        var modifiers = (keyData.HasFlag(Keys.Control) ? HotkeyModifiers.Ctrl : 0)
            | (keyData.HasFlag(Keys.Alt) ? HotkeyModifiers.Alt : 0)
            | (keyData.HasFlag(Keys.Shift) ? HotkeyModifiers.Shift : 0);
        Choose(new global::LCGoL.Core.Settings.Hotkey((int)key, modifiers).ToString());
        return true;
    }

    private void Choose(string hotkey)
    {
        Text = hotkey;
        Chosen?.Invoke(this, EventArgs.Empty);
    }
}
