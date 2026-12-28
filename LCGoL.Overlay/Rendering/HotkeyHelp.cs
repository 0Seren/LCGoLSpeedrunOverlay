using LCGoL.Core.Game;
using LCGoL.Core.Settings;

namespace LCGoL.Overlay.Rendering;

/// <summary>In the main menu, lists the keys above the spinning rectangle, with what is on.</summary>
internal sealed class HotkeyHelp(Func<OverlaySettings> settings, Func<(string Text, bool Problem)?> recording)
    : IWidget
{
    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        if (state != GameState.InMainMenu)
            return;

        var area = ScreenLayout.HotkeyHelp(canvas.Width, canvas.Height);
        canvas.Fill(area, Colors.PanelBackground);

        int lineHeight = canvas.Height / 55;
        int left = area.Left + 10;
        int top = area.Top + 6;
        var current = settings();

        canvas.Text(Key(HotkeyAction.IlMode) + (current.IlMode ? "IL mode: on (no full runs)" : "IL mode: off"), left, top,
            current.IlMode ? Colors.Yellow : Colors.White);
        canvas.Text($"{Key(HotkeyAction.LevelTime)}Level time: {OnOff(current.ShowLevelTime)}", left, top + lineHeight, Colors.White);
        canvas.Text($"{Key(HotkeyAction.Splits)}Splits: {OnOff(current.ShowSplits)}", left, top + 2 * lineHeight, Colors.White);
        canvas.Text(Key(HotkeyAction.Debug) + (current.ShowDebug ? "Debug: on (runs do not count)" : "Debug: off"), left,
            top + 3 * lineHeight, current.ShowDebug ? Colors.Red : Colors.White);

        if (recording() is var (text, problem))
            canvas.Text(Key(HotkeyAction.Recording) + text, left, top + 4 * lineHeight, problem ? Colors.Red : Colors.White);

        string Key(HotkeyAction action) =>
            Hotkey.TryParse(current.KeyFor(action), out var hotkey) && hotkey != Hotkey.None ? $"{hotkey}  " : "";
    }

    private static string OnOff(bool on) => on ? "on" : "off";
}
