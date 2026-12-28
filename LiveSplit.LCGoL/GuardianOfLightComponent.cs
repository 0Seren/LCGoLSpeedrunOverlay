using System.Xml;
using LCGoL.Core.Timing;
using LiveSplit.Model;
using LiveSplit.UI;
using LiveSplit.UI.Components;
using Timer = System.Windows.Forms.Timer;

namespace LiveSplit.LCGoL;

/// <summary>
/// Drives LiveSplit's timer from the game. LiveSplit owns the run: its game time is the run's load
/// removed time, and this only tells it when to start, split, pause and reset.
/// </summary>
internal sealed class GuardianOfLightComponent : LogicComponent
{
    private const int PollMilliseconds = 15;

    private readonly TimerModel _timer;
    private readonly GameWatcher _watcher = new();
    private readonly OverlayLauncher _overlay = new();
    private readonly RunPublisher _publisher;
    private readonly SharedSettings _shared = new();
    private readonly SettingsPage _settings;
    private readonly LevelTimesWindow _levelTimes;
    private readonly Timer _poll = new() { Interval = PollMilliseconds };

    public GuardianOfLightComponent(LiveSplitState state)
    {
        _timer = new TimerModel { CurrentState = state };
        _publisher = new RunPublisher(state);
        _levelTimes = new LevelTimesWindow(() => _shared.Current.VideoFolder);
        _settings = new SettingsPage(_shared, _levelTimes.Open);
        ContextMenuControls = new Dictionary<string, Action> { ["Lara Croft: GoL - Level times and videos"] = _levelTimes.Open };
        state.OnStart += OnStart;
        _poll.Tick += OnPoll;
        _poll.Start();
        Log.Write($"Autosplitter {typeof(GuardianOfLightComponent).Assembly.GetName().Version} started.");
    }

    public override string ComponentName => "Lara Croft and the Guardian of Light";

    private LiveSplitState State => _timer.CurrentState;

    // The runner can also start the timer by hand, and that needs game time too.
    private void OnStart(object sender, EventArgs e) => _timer.InitializeGameTime();

    private void OnPoll(object sender, EventArgs e)
    {
        try
        {
            if (_shared.Refresh())
                _settings.Fill();

            Apply(_watcher.Update(startRuns: !_shared.Current.IlMode));
            _publisher.Update(_watcher.GameId);
            _overlay.Update(_settings.ShowOverlay ? _watcher.GameId : null);
            StopIfSettingsAreInvalid();
        }
        catch (Exception exception)
        {
            // An exception here would show LiveSplit's crash dialog in the middle of a run.
            Log.WriteOnce(exception.ToString());
        }
    }

    private void Apply(RunSignals signals)
    {
        if (signals == RunSignals.None)
            return;

        if (signals.HasFlag(RunSignals.Reset))
            _timer.Reset();

        if (signals.HasFlag(RunSignals.Start))
        {
            // After a crash the game comes back without a Reset, and Start does nothing during a run.
            _timer.Reset();
            _timer.Start();
        }

        if (signals.HasFlag(RunSignals.Split))
            _timer.Split();

        if (signals.HasFlag(RunSignals.LoadStarted))
            State.IsGameTimePaused = true;

        if (signals.HasFlag(RunSignals.LoadFinished))
            State.IsGameTimePaused = false;

        Log.Write($"{signals}: {_watcher.Game.Level} ({_watcher.Game.AreaCode}), "
            + $"load removed time {State.CurrentTime.GameTime:h\\:mm\\:ss\\.fff}, timer {State.CurrentPhase}.");
    }

    private void StopIfSettingsAreInvalid()
    {
        // The refresh rate is not known while the game starts and closes.
        var game = _watcher.Game;
        if (State.CurrentPhase != TimerPhase.Running || game.GameTime == TimeSpan.Zero || game.RefreshRate == 0
            || game.HasValidDisplaySettings)
        {
            return;
        }

        // Reset first: polling goes on while the message is up.
        _timer.Reset(false);
        Log.Write($"Run stopped: refresh rate {game.RefreshRate}, presentation interval {game.PresentationInterval}.");
        MessageBox.Show(
            "VSync must be on and the refresh rate must be 60 Hz. The timer has been stopped.",
            ComponentName, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
    }

    public override void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode)
    {
    }

    public override XmlNode GetSettings(XmlDocument document) => _settings.ToXml(document);

    public override void SetSettings(XmlNode settings) => _settings.ReadXml(settings);

    public override Control GetSettingsControl(LayoutMode mode) => _settings;

    public override void Dispose()
    {
        State.OnStart -= OnStart;
        _poll.Dispose();
        _overlay.Dispose();
        _publisher.Dispose();
        _watcher.Dispose();
        _settings.Dispose();
        _levelTimes.Dispose();
    }
}
