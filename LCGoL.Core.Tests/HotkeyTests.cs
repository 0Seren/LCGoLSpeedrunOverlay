using LCGoL.Core.Settings;

namespace LCGoL.Core.Tests;

public class HotkeyTests
{
    private const int F6 = 0x75, Shift = 0x10, Ctrl = 0x11;

    private readonly HashSet<int> _down = [];
    private readonly HotkeyWatcher _watcher;

    public HotkeyTests() => _watcher = new HotkeyWatcher(_down.Contains);

    private HotkeyAction? Press(params int[] keys)
    {
        _down.Clear();
        _watcher.Pressed();
        _down.UnionWith(keys);
        return _watcher.Pressed();
    }

    [Theory]
    [InlineData("F6", F6, HotkeyModifiers.None)]
    [InlineData("ctrl + shift + f6", F6, HotkeyModifiers.Ctrl | HotkeyModifiers.Shift)]
    [InlineData("NumPad5", 0x65, HotkeyModifiers.None)]
    [InlineData("Alt+K", 'K', HotkeyModifiers.Alt)]
    [InlineData("", 0, HotkeyModifiers.None)]
    public void Reads_keys(string text, int key, HotkeyModifiers modifiers)
    {
        Assert.True(Hotkey.TryParse(text, out var hotkey));
        Assert.Equal(new Hotkey(key, modifiers), hotkey);

        // And writes them so that they can be read again.
        Assert.True(Hotkey.TryParse(hotkey.ToString(), out var again));
        Assert.Equal(hotkey, again);
    }

    [Theory]
    [InlineData("F25")]
    [InlineData("Escape")]
    [InlineData("Banana+F6")]
    [InlineData("Ctrl+")]
    [InlineData("None+F6")]
    public void Refuses_what_is_not_a_key(string text) => Assert.False(Hotkey.TryParse(text, out _));

    [Fact]
    public void The_default_keys_all_work()
    {
        _watcher.Bind(new OverlaySettings());

        Assert.Equal(
            [HotkeyAction.IlMode, HotkeyAction.LevelTime, HotkeyAction.Splits, HotkeyAction.Debug, HotkeyAction.Recording],
            Enumerable.Range(0x74, 5).Select(key => Press(key)!.Value));
    }

    [Fact]
    public void Holding_a_key_is_one_press()
    {
        _watcher.Bind(new OverlaySettings());

        Assert.Equal(HotkeyAction.LevelTime, Press(F6));
        Assert.Null(_watcher.Pressed());
    }

    [Fact]
    public void The_key_that_asks_for_more_wins()
    {
        _watcher.Bind(new OverlaySettings().WithKey(HotkeyAction.Splits, "Ctrl+F6"));

        Assert.Equal(HotkeyAction.LevelTime, Press(F6));
        Assert.Equal(HotkeyAction.LevelTime, Press(F6, Shift)); // Shift may be in use in the game.
        Assert.Equal(HotkeyAction.Splits, Press(F6, Ctrl));
    }

    [Fact]
    public void A_key_held_while_it_is_chosen_is_not_pressed()
    {
        _down.Add(F6);
        _watcher.Bind(new OverlaySettings());

        Assert.Null(_watcher.Pressed());
    }

    [Fact]
    public void A_key_does_one_thing()
    {
        var settings = new OverlaySettings().WithKey(HotkeyAction.IlMode, "f6");

        Assert.Equal("f6", settings.IlModeKey);
        Assert.Equal("", settings.LevelTimeKey);
        Assert.Equal("F7", settings.SplitsKey);
    }
}
