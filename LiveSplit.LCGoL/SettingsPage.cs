using System.Xml;
using LCGoL.Core.Settings;

namespace LiveSplit.LCGoL;

/// <summary>
/// The component's settings. Whether to show the overlay is LiveSplit's to keep, with the layout or splits.
/// The rest are the overlay's own, so they are saved in its file at once, and may change there while this is open.
/// </summary>
internal sealed class SettingsPage : UserControl
{
    private const string ShowOverlayName = "ShowOverlay";
    private const int KeyLeft = 330;

    private static readonly string[] Recordings = ["Automatic, by free space", "1080p", "720p", "Off"];

    private readonly SharedSettings _shared;
    private readonly CheckBox _showOverlay;
    private readonly CheckBox _ilMode;
    private readonly CheckBox _levelTime;
    private readonly CheckBox _splits;
    private readonly CheckBox _debug;
    private readonly ComboBox _recording;
    private readonly TextBox _videoFolder;
    private readonly Button _defaultFolder;
    private readonly Dictionary<HotkeyAction, HotkeyBox> _keys = [];
    private bool _filling;

    public SettingsPage(SharedSettings shared, Action openLevelTimes)
    {
        _shared = shared;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(460, 395);

        _showOverlay = AddCheckBox("Show the overlay in the game", 10);
        AddLabel("Splits, level times, leaderboards and videos of levels, inside the game.", 28, 30);

        AddLabel("Key", KeyLeft, 56);
        _ilMode = AddCheckBox("IL mode: do not start full runs", 74, HotkeyAction.IlMode,
            (settings, on) => settings with { IlMode = on });
        AddLabel("For practising Temple of Light. A run already under way goes on.", 28, 94);

        AddLabel("In the overlay", 10, 124);
        _levelTime = AddCheckBox("Level time and best", 144, HotkeyAction.LevelTime,
            (settings, on) => settings with { ShowLevelTime = on });
        _splits = AddCheckBox("Full run splits", 170, HotkeyAction.Splits,
            (settings, on) => settings with { ShowSplits = on });
        _debug = AddCheckBox("Debug panel (attempts do not count)", 196, HotkeyAction.Debug,
            (settings, on) => settings with { ShowDebug = on });

        AddLabel("Record levels", 10, 228);
        _recording = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(110, 224),
            Width = 200,
        };
        _recording.Items.AddRange(Recordings);
        _recording.SelectedIndexChanged += (_, _) => Change(WithRecording(_recording.SelectedIndex));
        Controls.Add(_recording);
        AddKey(HotkeyAction.Recording, 224);

        AddLabel("Video folder", 10, 258);
        _videoFolder = new TextBox { ReadOnly = true, Location = new Point(110, 254), Width = 200 };
        Controls.Add(_videoFolder);
        AddButton("Browse...", KeyLeft, 252, ChooseFolder);
        _defaultFolder = AddButton("Default", KeyLeft + 62, 252,
            () => Change(_shared.Current with { VideoFolder = null }));

        AddButton("Level times and videos...", 110, 282, openLevelTimes).Width = 200;

        AddLabel("Click a key's box and press the key you want, with Ctrl, Alt or Shift if you like." + Environment.NewLine
            + "Backspace leaves it without a key. Keys work in the game while the overlay is shown.", 10, 318);
        AddLabel("Everything but the first box is shared with the stand-alone overlay and saved at once," + Environment.NewLine
            + "also if you press Cancel.", 10, 354);

        Fill();
    }

    /// <summary>Off unless asked for: nothing is put into anyone's game without their say.</summary>
    public bool ShowOverlay => _showOverlay.Checked;

    public XmlNode ToXml(XmlDocument document)
    {
        var settings = document.CreateElement("Settings");
        var showOverlay = document.CreateElement(ShowOverlayName);
        showOverlay.InnerText = ShowOverlay.ToString();
        settings.AppendChild(showOverlay);
        return settings;
    }

    public void ReadXml(XmlNode settings) =>
        _showOverlay.Checked = bool.TryParse(settings[ShowOverlayName]?.InnerText, out bool show) && show;

    /// <summary>Shows the settings as they are now. Call when they have changed elsewhere.</summary>
    public void Fill()
    {
        _filling = true;
        var current = _shared.Current;
        _ilMode.Checked = current.IlMode;
        _levelTime.Checked = current.ShowLevelTime;
        _splits.Checked = current.ShowSplits;
        _debug.Checked = current.ShowDebug;
        _recording.SelectedIndex = !current.RecordVideos ? 3 : current.VideoResolution switch
        {
            "1080p" => 1,
            "720p" => 2,
            _ => 0,
        };
        _videoFolder.Text = current.VideoFolder is { Length: > 0 } folder ? folder : @"Videos\LCGoL";
        _defaultFolder.Enabled = current.VideoFolder is { Length: > 0 };
        foreach (var key in _keys)
            key.Value.Hotkey = current.KeyFor(key.Key);
        _filling = false;
    }

    private OverlaySettings WithRecording(int choice) => choice switch
    {
        1 => _shared.Current with { RecordVideos = true, VideoResolution = "1080p" },
        2 => _shared.Current with { RecordVideos = true, VideoResolution = "720p" },
        3 => _shared.Current with { RecordVideos = false },
        _ => _shared.Current with { RecordVideos = true, VideoResolution = "Auto" },
    };

    private void Change(OverlaySettings settings)
    {
        if (_filling)
            return;

        _shared.Change(settings);
        Fill(); // A key may have been taken from something else.
    }

    private void ChooseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Where to keep the videos of your levels",
            SelectedPath = _shared.Current.VideoFolder ?? "",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            Change(_shared.Current with { VideoFolder = dialog.SelectedPath });
    }

    private CheckBox AddCheckBox(string text, int top)
    {
        var box = new CheckBox { Text = text, AutoSize = true, Location = new Point(12, top) };
        Controls.Add(box);
        return box;
    }

    private CheckBox AddCheckBox(string text, int top, HotkeyAction action,
        Func<OverlaySettings, bool, OverlaySettings> change)
    {
        var box = AddCheckBox(text, top);
        box.CheckedChanged += (_, _) => Change(change(_shared.Current, box.Checked));
        AddKey(action, top - 2);
        return box;
    }

    private void AddKey(HotkeyAction action, int top)
    {
        var box = new HotkeyBox { Location = new Point(KeyLeft, top), Width = 118 };
        box.Chosen += (_, _) => Change(_shared.Current.WithKey(action, box.Hotkey));
        _keys.Add(action, box);
        Controls.Add(box);
    }

    private void AddLabel(string text, int left, int top) =>
        Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(left, top) });

    private Button AddButton(string text, int left, int top, Action click)
    {
        var button = new Button { Text = text, Location = new Point(left, top), Width = 60 };
        button.Click += (_, _) => click();
        Controls.Add(button);
        return button;
    }
}
