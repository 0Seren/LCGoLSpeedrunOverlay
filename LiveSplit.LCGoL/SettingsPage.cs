using System.Xml;

namespace LiveSplit.LCGoL;

/// <summary>The component's settings, which LiveSplit shows and keeps with the layout or splits.</summary>
internal sealed class SettingsPage : UserControl
{
    private const string ShowOverlayName = "ShowOverlay";

    private readonly CheckBox _showOverlay = new()
    {
        Text = "Show the overlay in the game",
        AutoSize = true,
        Location = new Point(10, 10),
    };

    public SettingsPage()
    {
        var explanation = new Label
        {
            Text = "Adds splits, level times, leaderboards and video recording of levels inside the game. "
                + "It can be turned on and off while the game runs. Videos can be turned off in the game's main menu with F9.",
            Location = new Point(27, 34),
            Size = new Size(420, 60),
        };

        Size = new Size(460, 110);
        Controls.Add(_showOverlay);
        Controls.Add(explanation);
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
}
