using System.ComponentModel;
using System.Diagnostics;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;

namespace LiveSplit.LCGoL;

/// <summary>
/// The runner's level times with their videos: the best of each level, or every attempt. Meant for looking
/// back and for sending a time in to the leaderboard.
/// </summary>
internal sealed class LevelTimesWindow : Form
{
    private sealed record Entry(RunRecord Run, string? Video);

    private readonly Func<string?> _videoFolder;
    private readonly ComboBox _show = NewList(190);
    private readonly ComboBox _level = NewList(170);
    private readonly ListView _list = new()
    {
        View = System.Windows.Forms.View.Details,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        ShowItemToolTips = true,
        Dock = DockStyle.Fill,
    };

    private readonly TextBox _path = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly Button _play = NewButton("Play video");
    private readonly Button _folder = NewButton("Show in folder");
    private readonly Button _copy = NewButton("Copy for the leaderboard");
    private readonly Label _status = new() { AutoSize = true, Anchor = AnchorStyles.Left };

    /// <param name="videoFolder">Gives the folder chosen in the settings.</param>
    public LevelTimesWindow(Func<string?> videoFolder)
    {
        _videoFolder = videoFolder;
        Text = "Level times and videos";
        ClientSize = new Size(855, 440);
        MinimumSize = new Size(640, 300);
        ShowIcon = false;
        StartPosition = FormStartPosition.CenterScreen;

        _show.Items.AddRange(["Best of each level", "Every attempt, newest first"]);
        _show.SelectedIndex = 0;
        _level.Items.Add("All levels");
        for (var level = GameLevel.TempleOfLight; level <= GameLevel.XolotlsStronghold; level++)
            _level.Items.Add(level.FullName());
        _level.SelectedIndex = 0;

        foreach (var (name, width) in new[]
                 { ("Level", 140), ("Mode", 50), ("Time", 75), ("To best", 75), ("Date", 140), ("Runner", 90), ("Leaderboard", 160), ("Video", 60) })
        {
            _list.Columns.Add(name, width);
        }

        var top = NewRow();
        top.Controls.AddRange([_show, _level]);
        var buttons = NewRow();
        buttons.Controls.AddRange([_play, _folder, _copy, _status]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(6) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(_list, 0, 1);
        layout.Controls.Add(_path, 0, 2);
        layout.Controls.Add(buttons, 0, 3);
        Controls.Add(layout);

        _show.SelectedIndexChanged += (_, _) => Fill();
        _level.SelectedIndexChanged += (_, _) => Fill();
        _list.SelectedIndexChanged += (_, _) => ShowSelected();
        _list.DoubleClick += (_, _) => PlayVideo();
        _play.Click += (_, _) => PlayVideo();
        _folder.Click += (_, _) => ShowInFolder();
        _copy.Click += (_, _) => CopyRow();

        // Closing only hides it. It is filled again each time it is opened.
        FormClosing += (_, e) =>
        {
            if (e.CloseReason != CloseReason.UserClosing)
                return;

            e.Cancel = true;
            Hide();
        };
    }

    private Entry? Selected => _list.SelectedItems.Count == 1 ? (Entry)_list.SelectedItems[0].Tag : null;

    public void Open()
    {
        Fill();
        Show();
        Activate();
    }

    private void Fill()
    {
        IReadOnlyList<RunRecord> all;
        try
        {
            all = LevelTimes.Load();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            all = [];
            Log.Write($"Level times could not be read: {e.Message}");
        }

        var published = LevelTimes.Published();
        var bests = all.Where(run => run.IsValid)
            .GroupBy(run => (run.Board, run.RunnerId))
            .ToDictionary(group => group.Key, group => group.OrderBy(run => run.TimeMilliseconds).ThenBy(run => run.Date).First());

        var shown = _show.SelectedIndex == 0
            ? bests.Values.OrderBy(run => run.Level).ThenBy(run => run.Mode).ThenBy(run => run.RunnerName)
            : all.OrderByDescending(run => run.Date);

        var videos = new Dictionary<string, string[]>();
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var run in shown.Where(run => _level.SelectedIndex == 0 || (int)run.Level == _level.SelectedIndex - 1))
        {
            bests.TryGetValue((run.Board, run.RunnerId), out var best);
            _list.Items.Add(NewItem(run, best, published, videos));
        }

        _list.EndUpdate();
        _status.Text = all.Count == 0 ? "No levels yet. They are timed while the overlay is shown in the game." : "";
        ShowSelected();
    }

    private ListViewItem NewItem(RunRecord run, RunRecord? best, IReadOnlyList<RunRecord> published,
        IDictionary<string, string[]> videos)
    {
        bool isBest = ReferenceEquals(run, best);
        var video = LevelTimes.Video(run, _videoFolder(), videos);
        var item = new ListViewItem(
        [
            run.Level.FullName(),
            run.Mode == PlayerMode.Coop ? "Co-op" : "Solo",
            run.Time.ToTimerString(),
            !run.IsValid ? "not valid" : isBest ? "best" : (run.Time - best!.Time).ToDifferenceString(),
            run.Date.ToLocalTime().ToString("g"),
            run.RunnerName,
            isBest ? Submitted(run, published) : "",
            video is null ? "" : "yes",
        ])
        {
            Tag = new Entry(run, video),
            ToolTipText = video ?? "",
        };

        if (!run.IsValid)
            item.ForeColor = SystemColors.GrayText;
        else if (isBest && _show.SelectedIndex != 0)
            item.Font = new Font(_list.Font, FontStyle.Bold);

        return item;
    }

    /// <summary>Whether a best has reached the community's sheet.</summary>
    private static string Submitted(RunRecord best, IReadOnlyList<RunRecord> published)
    {
        if (published.Count == 0)
            return "";

        // Rows from before SteamIDs were asked for have only a name.
        var there = published
            .Where(run => run.Board == best.Board && (run.RunnerId == best.RunnerId
                || string.Equals(run.RunnerName, best.RunnerName, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(run => run.TimeMilliseconds)
            .FirstOrDefault();
        return there is null ? "not submitted"
            : there.TimeMilliseconds > best.TimeMilliseconds ? $"faster than {there.Time.ToTimerString()} there"
            : "submitted";
    }

    private void ShowSelected()
    {
        var selected = Selected;
        _path.Text = selected switch
        {
            null => "",
            { Video: { } video } => video,
            _ => "No video of this attempt.",
        };
        _play.Enabled = _folder.Enabled = selected?.Video is not null;
        _copy.Enabled = selected is { Run.IsValid: true };
        if (selected is not null)
            _status.Text = "";
    }

    private void PlayVideo()
    {
        if (Selected?.Video is { } video)
            Run(new ProcessStartInfo(video) { UseShellExecute = true });
    }

    private void ShowInFolder()
    {
        if (Selected?.Video is { } video)
            Run(new ProcessStartInfo("explorer.exe", $"/select,\"{video}\""));
    }

    private void Run(ProcessStartInfo start)
    {
        try
        {
            using var process = Process.Start(start);
        }
        catch (Exception e) when (e is Win32Exception or FileNotFoundException)
        {
            _status.Text = e.Message; // It may have made way for a newer video since the list was filled.
        }
    }

    private void CopyRow()
    {
        if (Selected is not { } selected)
            return;

        try
        {
            Clipboard.SetText(SheetRow.For(selected.Run));
            _status.Text = "Copied as a row of the sheet. Add a link to your video at the end.";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            _status.Text = "Another program is using the clipboard. Try again.";
        }
    }

    private static ComboBox NewList(int width) => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };

    private static Button NewButton(string text) => new() { Text = text, AutoSize = true };

    private static FlowLayoutPanel NewRow() => new() { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
}
