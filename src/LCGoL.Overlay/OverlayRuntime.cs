using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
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
    private readonly GameReader _reader = new(new ProcessMemory());
    private readonly GameStateTracker _tracker = new();
    private readonly LevelTimer _timer = new(TimeProvider.System);
    private readonly RunRecorder _runs;
    private readonly NewBestSound _newBestSound;
    private readonly OverlayRenderer _renderer;

    private GameSnapshot _game;
    private volatile bool _stopRequested;

    public OverlayRuntime()
    {
        // Not the temp folder: these are the runner's records.
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LCGoLOverlay");
        var history = new RunHistory(Path.Combine(data, "runs.jsonl"), e => Log.Write($"Run history: {e.Message}"));

        _runs = new RunRecorder(history, SteamAccount.CurrentRunner(), TimeProvider.System);
        _newBestSound = new NewBestSound(data);
        _renderer = new(new StatusPanel(_timer, _runs), new SettingsIndicator());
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

        _game = _reader.Read(_game);
        if (_tracker.Update(_game))
        {
            Log.Write($"State: {_tracker.State}. Level: {_game.Level}, area: '{_game.AreaCode}', " +
                      $"players: {_game.PlayerCount}, game time: {_game.GameTime.ToTimerString()}");
        }

        var timerEvent = _timer.Update(_tracker.State, _game);
        if (timerEvent != LevelTimerEvent.None)
        {
            Log.Write($"IL timer {timerEvent}: {_timer.Level}, {_timer.Time.ToTimerString()}" +
                      (_timer.IsValid ? "" : " (invalid display settings)"));
        }

        if (timerEvent == LevelTimerEvent.Finished && _runs.Record(_timer).IsImprovement)
            _newBestSound.Play();

        _renderer.Draw(device, _tracker.State, _game);
    }

    public void OnBeforeReset()
    {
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
        _renderer.Dispose();
        DeviceHooks.Remove();
    }
}
