using System.Diagnostics;
using LCGoL.Core.Display;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Recording;
using LCGoL.Core.Settings;
using LCGoL.Core.Timing;
using LCGoL.Overlay.Diagnostics;
using LCGoL.Overlay.Direct3D;
using LCGoL.Overlay.Game;
using LCGoL.Overlay.Hooking;
using LCGoL.Overlay.Platform;
using LCGoL.Overlay.Rendering;

namespace LCGoL.Overlay;

/// <summary>Connects the game reader, the state tracker and the renderer to the game's frames.</summary>
internal sealed class OverlayRuntime : IDeviceListener
{
    private static readonly TimeSpan SettingsRefreshInterval = TimeSpan.FromSeconds(0.5);

    private readonly GameReader _reader = new(new ProcessMemory());
    private readonly GameStateTracker _tracker = new();
    private readonly LevelTimer _timer = new(TimeProvider.System);
    private readonly RunRecorder _runs;
    private readonly ResultsScreen _results = new();
    private readonly SheetLeaderboard _published;
    private readonly RunRules _rules = new(TimeProvider.System);
    private readonly FullRunTimer _fullRun = new(TimeProvider.System);
    private readonly FullRunRecorder _fullRuns;
    private readonly FullRunView _ownRun;
    private readonly LiveSplitRun _liveSplit = new();
    private readonly NewBestSound _newBestSound;
    private readonly OverlayRenderer _renderer;
    private readonly SettingsStore _settings;
    private readonly Timer _settingsRefresh;
    private readonly Hotkeys _hotkeys = new();
    private OverlaySettings? _applied;
    private readonly LevelRecording _recording = new();
    private readonly VideoRecorder _video = new();
    private Device9 _device;
    private long _folderLimit;
    private bool _prepared;
    private long _lastPresent;
    private (string Text, bool Problem)? _recordingStatus;
    private string? _recordingTest = Environment.GetEnvironmentVariable("LCGOL_RECORD_TEST");
    private bool _testing;

    private GameSnapshot _game;
    private volatile bool _stopRequested;
    private bool _lost; // The game does not have the screen.

    public OverlayRuntime()
    {
        // Not the temp folder: these are the runner's records.
        // The override keeps the smoke test away from them.
        var data = Environment.GetEnvironmentVariable("LCGOL_OVERLAY_DATA")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LCGoLOverlay");
        static void OnHistoryError(Exception e) => Log.Write($"Run history: {e.Message}");
        var levels = new RunHistory(Path.Combine(data, "runs.jsonl"), OnHistoryError);
        var fullRuns = FullRunRecorder.OpenHistory(Path.Combine(data, "fullruns.jsonl"), OnHistoryError);
        var runner = SteamAccount.CurrentRunner();

        var download = new LeaderboardDownload(data, () => _settings?.Current.LeaderboardUrl);
        _published = new SheetLeaderboard(download.Fetch, download.CachePath, runner,
            TimeProvider.System, Log.Write);
        _runs = new RunRecorder(levels, runner, TimeProvider.System, _published);
        _fullRuns = new FullRunRecorder(fullRuns, runner, TimeProvider.System);
        _ownRun = new FullRunView(_fullRun, _fullRuns);
        _newBestSound = new NewBestSound(data);
        _settings = new SettingsStore(Path.Combine(data, "settings.json"),
            e => Log.Write($"Settings: {e.Message}"));
        _settingsRefresh = new Timer(_ => _settings.Refresh(), null, SettingsRefreshInterval, SettingsRefreshInterval);
        _published.Refresh();

        _renderer = new(
            new Optional(new SplitsPanel(CurrentRun, () => _settings.Current.IlMode), () => _settings.Current.ShowSplits),
            new Optional(new LevelTimePanel(_timer, _runs), () => _settings.Current.ShowLevelTime),
            new Optional(new StatusPanel(), () => _settings.Current.ShowDebug),
            new LeaderboardPanel(_results, _runs),
            new HotkeyHelp(() => _settings.Current, () => _recordingStatus),
            new SettingsIndicator(() => _settings.Current));
    }

    public void Start() => DeviceHooks.Install(this);

    /// <summary>
    /// Safe to call from any thread. The render thread does the actual stopping at its next call, because
    /// only it may release video memory, and the Reset hook must stay until that has happened.
    /// </summary>
    public void RequestStop() => _stopRequested = true;

    public void OnEndScene(Device9 device)
    {
        if (_stopRequested)
        {
            Shutdown();
            return;
        }

        _device = device;
        long started = Stopwatch.GetTimestamp();
        ApplyHotkeys();
        ApplySettings();

        _game = _reader.Read(_game);
        if (_tracker.Update(_game))
        {
            Log.Write($"State: {_tracker.State}. Level: {_game.Level}, area: '{_game.AreaCode}', " +
                      $"players: {_game.PlayerCount}, game time: {_game.GameTime.ToTimerString()}");
        }

        // Before the timers move on, so that an attempt cannot finish while still marked as counting.
        if (_settings.Current.ShowDebug)
        {
            _timer.Invalidate();
            _fullRun.Invalidate();
        }

        var timerEvent = _timer.Update(_tracker.State, _game);
        if (timerEvent != LevelTimerEvent.None)
        {
            Log.Write($"IL timer {timerEvent}: {_timer.Level}, {_timer.Time.ToTimerString()}" +
                      (_timer.IsValid ? "" : " (invalid)"));
        }

        var finished = timerEvent == LevelTimerEvent.Finished ? _runs.Record(_timer) : null;
        if (finished is { IsImprovement: true })
            _newBestSound.Play();

        bool wasUp = _results.IsUp;
        _results.Update(_tracker.State, _game, finished);
        if (_results.IsUp && !wasUp)
            _published.Refresh(); // Admins may have added runs since the last level.

        UpdateRecording(timerEvent, finished);
        UpdateFullRun();
        if (!_lost)
            _renderer.Draw(device, _tracker.State, _game);

        // To tell a pause of the game's own from one the overlay causes.
        var taken = Stopwatch.GetElapsedTime(started);
        if (taken.TotalMilliseconds > 50)
            Log.Write($"The overlay took {taken.TotalMilliseconds:0} ms on one frame.");
    }

    private void ApplyHotkeys()
    {
        var current = _settings.Current;
        var changed = _hotkeys.Pressed() switch
        {
            HotkeyAction.IlMode => current with { IlMode = !current.IlMode },
            HotkeyAction.LevelTime => current with { ShowLevelTime = !current.ShowLevelTime },
            HotkeyAction.Splits => current with { ShowSplits = !current.ShowSplits },
            HotkeyAction.Debug => current with { ShowDebug = !current.ShowDebug },
            HotkeyAction.Recording => current.WithNextRecording(RecordingHeight()),
            _ => current,
        };

        if (changed != current)
            _settings.Change(changed);
    }

    /// <summary>Takes up changes, whether made with a key here or in LiveSplit's settings.</summary>
    private void ApplySettings()
    {
        var current = _settings.Current;
        if (ReferenceEquals(current, _applied))
            return;

        _hotkeys.Bind(current);
        _rules.StartsRuns = !current.IlMode;
        _recordingStatus = null; // The menu says what was chosen.
        Log.Write($"Settings{(_applied is null ? "" : " changed")}: {current}");
        _applied = current;
    }

    private void UpdateRecording(LevelTimerEvent timerEvent, RunResult? finished)
    {
        var step = _recording.Update(timerEvent, _tracker.State, RecordingClock.Now);
        if (step.FinishedUntil is { } until && finished is not null)
            _video.Finished(finished.Run, _timer.Players, until, _folderLimit);

        if (step.End is { } end)
            _video.End(end.Keep, end.HoldUntil);

        if (step.Start && _settings.Current.RecordVideos)
            StartRecording();

        if (_tracker.State != GameState.InLoadScreen)
        {
            _prepared = false;
        }
        else if (!_lost && !_prepared && !_recording.IsRecording && _settings.Current.RecordVideos)
        {
            _prepared = true;
            PrepareRecording();
        }

        // What the menu says is worked out on the way into it, not on every frame.
        if (_tracker.State == GameState.InMainMenu && _recordingStatus is null)
            _recordingStatus = DescribeRecording();
        else if (_tracker.State != GameState.InMainMenu)
            _recordingStatus = null;
    }

    private void PrepareRecording()
    {
        try
        {
            if (Recordings.Plan(_settings.Current) is { } plan)
                _video.Prepare(new VideoLibrary(Recordings.Folder(_settings.Current)).NewWorkingPath(), plan.Height, _device);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Log.Write($"Not recording: {e.Message}");
        }
    }

    private void StartRecording()
    {
        try
        {
            if (Recordings.Plan(_settings.Current) is not { } plan)
            {
                Log.Write("Not recording: under 10 GB free on the videos' drive.");
                return;
            }

            _recording.Longest = plan.Longest;
            _folderLimit = plan.FolderLimit;
            _video.Start(new VideoLibrary(Recordings.Folder(_settings.Current)).NewWorkingPath(), plan.Height, plan.Longest);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Log.Write($"Not recording: {e.Message}");
        }
    }

    private (string Text, bool Problem) DescribeRecording()
    {
        if (!_settings.Current.RecordVideos)
            return ("Recording: off", false);

        if (!_video.Connect())
            return ("Not recording: no recorder", true);

        try
        {
            return Recordings.Plan(_settings.Current) is { } plan
                ? ($"Recording: {plan.Height}p" + (_settings.Current.VideoResolution is "1080p" or "720p" ? "" : " (auto)"), false)
                : ("Not recording: low disk space", true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return ("Not recording: bad video folder", true);
        }
    }

    // Logged whether or not anything is being recorded, so that the two can be compared.
    private void NotePause()
    {
        long now = Stopwatch.GetTimestamp();
        if (_timer.Status == LevelTimerStatus.Running && _lastPresent != 0
            && Stopwatch.GetElapsedTime(_lastPresent, now).TotalMilliseconds is > 250 and var pause)
        {
            var recording = _recording.IsRecording && _settings.Current.RecordVideos ? "on" : "off";
            Log.Write($"No frame was shown for {pause:0} ms, {_timer.Time.TotalSeconds:0.0} s into the level. Recording is {recording}.");
        }

        _lastPresent = now;
    }

    public void OnPresent()
    {
        // The smoke test has no game to start a level with.
        if (_recordingTest is { } path)
        {
            _video.Start(path, 1080, TimeSpan.FromMinutes(20));
            _recordingTest = null;
            _testing = true;
        }

        NotePause();
        if (!_lost)
            _video.Capture(_device);
    }

    private int RecordingHeight()
    {
        try
        {
            return Recordings.Plan(_settings.Current)?.Height ?? 720;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return 720;
        }
    }

    /// <summary>
    /// LiveSplit's run if it is there, so that there is one clock. Ours is timed and saved either way.
    /// </summary>
    private RunView CurrentRun()
    {
        if (_liveSplit.Current() is not { } run)
            return _ownRun.Current(_game.PlayerCount);

        // LiveSplit cannot know about the debug panel.
        bool invalid = _fullRun is { Status: not FullRunStatus.Idle, IsValid: false };
        return invalid && run.Status != FullRunStatus.Idle ? run with { IsValid = false } : run;
    }

    private void UpdateFullRun()
    {
        var signals = _rules.Update(_tracker.IsLoading, _game);
        var runEvent = _fullRun.Update(signals, _game);
        if (runEvent != FullRunEvent.None)
        {
            Log.Write($"Run {runEvent}: {_fullRun.Splits.Count} splits, {_fullRun.Time.ToTimerString()}" +
                      (_fullRun.IsValid ? "" : " (invalid)"));
        }

        if (_fullRuns.Observe(_fullRun, runEvent))
            _newBestSound.Play();
    }

    /// <summary>
    /// Lets go of the video memory at once, and not only when the game is tabbed back into, so that nothing of ours is
    /// left to do in the reset. It is created again when it is next needed.
    /// </summary>
    public void OnDeviceLost()
    {
        if (_lost)
            return;

        _lost = true;
        _video.Release();
        _renderer.Dispose();
        Log.Write("The game has lost the screen. Our video memory is released.");
    }

    public void OnScreenBack()
    {
        if (!_lost)
            return;

        _lost = false;
        Log.Write("The game has the screen again.");
    }

    public void OnBeforeReset()
    {
        _video.Release();
        _renderer.Dispose();

        if (_stopRequested)
            Shutdown();
    }

    public void OnError(Exception error)
    {
        Log.Write($"Overlay stopped after an error: {error}");
        Shutdown();
    }

    private void Shutdown()
    {
        if (_testing)
            _video.End(keep: true, RecordingClock.Now);

        _settingsRefresh.Dispose();
        _video.Dispose();
        _renderer.Dispose();
        DeviceHooks.Remove();
    }
}
