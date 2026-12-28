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

        canvas.Text($"F6  Level time: {OnOff(current.ShowLevelTime)}", left, top, Colors.White);
        canvas.Text($"F7  Splits: {OnOff(current.ShowSplits)}", left, top + lineHeight, Colors.White);
        canvas.Text(current.ShowDebug ? "F8  Debug: on (runs do not count)" : "F8  Debug: off", left, top + 2 * lineHeight,
            current.ShowDebug ? Colors.Red : Colors.White);

        if (recording() is var (text, problem))
            canvas.Text($"F9  {text}", left, top + 3 * lineHeight, problem ? Colors.Red : Colors.White);
    }

    private static string OnOff(bool on) => on ? "on" : "off";
}
