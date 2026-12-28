using LCGoL.Core.Display;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Tests;

public sealed class FullRunTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("lcgol-tests").FullName;
    private readonly ManualClock _clock = new();
    private readonly RunRules _rules;
    private readonly FullRunTimer _timer;

    private static readonly GameSnapshot Menu = new()
    {
        AreaCode = "",
        PlayerCount = 1,
        PresentationInterval = 1,
        RefreshRate = 60,
    };

    private static readonly GameSnapshot FirstLevelLoading = Menu with { AreaCode = RunRules.FirstAreaCode };

    private static readonly GameSnapshot FirstLevel = FirstLevelLoading with { GameTime = TimeSpan.FromSeconds(1) };

    public FullRunTests()
    {
        _rules = new RunRules(_clock);
        _timer = new FullRunTimer(_clock);
    }

    public void Dispose() => Directory.Delete(_directory, true);

    private FullRunEvent Step(GameSnapshot game, GameState state = GameState.InLevel) =>
        _timer.Update(_rules.Update(state == GameState.InLoadScreen, game), game);

    private FullRunEvent Start()
    {
        Step(FirstLevelLoading, GameState.InLoadScreen);
        Step(FirstLevelLoading);
        return Step(FirstLevel);
    }

    /// <summary>Plays for a while, then reaches the Level Complete screen of a level.</summary>
    private FullRunEvent Complete(GameLevel level, double seconds)
    {
        var playing = FirstLevel with { AreaCode = "somewhere", Level = level };
        Step(playing);
        _clock.Advance(seconds);
        return Step(playing with { IsOnEndScreen = true }, GameState.InEndScreen);
    }

    [Fact]
    public void The_view_shows_what_was_done_and_what_comes_next()
    {
        var history = FullRunRecorder.OpenHistory(Path.Combine(_directory, "view.jsonl"), e => Assert.Fail(e.Message));
        var recorder = new FullRunRecorder(history, new Runner("me", "Name"), _clock);
        var view = new FullRunView(_timer, recorder);

        Assert.Equal(["Light", "Grounds", "Spider", "Summoning"], view.Current(1).Rows.Select(row => row.Name));

        Start();
        Complete(GameLevel.TempleOfLight, 100);
        _clock.Advance(11);
        Complete(GameLevel.SpiderTomb, 50); // Out of order.
        _clock.Advance(11);
        Complete(GameLevel.TempleGrounds, 50);

        var run = view.Current(1);
        Assert.Equal(["Spider", "Grounds", "Summoning", "Gate"], run.Rows.Select(row => row.Name));
        Assert.Equal(2, run.Completed);
        Assert.Equal(TimeSpan.FromSeconds(161), run.Rows[0].Time);
        Assert.Null(run.Rows[2].Time);
        Assert.Equal(_timer.Time, run.Time);
    }

    [Fact]
    public void Starts_when_the_first_level_starts_counting() => Assert.Equal(FullRunEvent.Started, Start());

    [Fact]
    public void IL_mode_starts_no_run_but_lets_one_under_way_go_on()
    {
        _rules.StartsRuns = false;
        Assert.Equal(FullRunEvent.None, Start());
        Assert.Equal(FullRunEvent.None, Complete(GameLevel.TempleOfLight, 100));

        _rules.StartsRuns = true;
        _clock.Advance(11);
        Assert.Equal(FullRunEvent.Started, Start());

        _rules.StartsRuns = false;
        Assert.Equal(FullRunEvent.Split, Complete(GameLevel.TempleOfLight, 100));

        // Restarting ends it, and the next one does not start.
        Assert.Equal(FullRunEvent.Reset, Step(FirstLevelLoading, GameState.InLoadScreen));
        Assert.Equal(FullRunEvent.None, Step(FirstLevel));
    }

    [Fact]
    public void Attaching_part_way_through_the_first_level_does_not_start()
    {
        Step(FirstLevel);
        Step(FirstLevel);

        Assert.Equal(FullRunStatus.Idle, _timer.Status);
    }

    [Fact]
    public void Splits_on_each_level_without_counting_loads()
    {
        Start();
        Complete(GameLevel.TempleOfLight, 100);
        Step(FirstLevel with { AreaCode = "next" }, GameState.InLoadScreen);
        _clock.Advance(30);
        Step(FirstLevel with { AreaCode = "next" });
        Complete(GameLevel.TempleGrounds, 40);

        Assert.Equal(
            [new Split(GameLevel.TempleOfLight, TimeSpan.FromSeconds(100)), new Split(GameLevel.TempleGrounds, TimeSpan.FromSeconds(140))],
            _timer.Splits);
    }

    [Fact]
    public void Current_split_time_counts_from_the_last_split()
    {
        Start();
        _clock.Advance(10);
        Assert.Equal(TimeSpan.FromSeconds(10), _timer.CurrentSplitTime);

        Complete(GameLevel.TempleOfLight, 90);
        _clock.Advance(5);

        Assert.Equal(TimeSpan.FromSeconds(5), _timer.CurrentSplitTime);
        Assert.True(_timer.HasSplit(GameLevel.TempleOfLight));
    }

    [Fact]
    public void A_flickering_or_replayed_end_screen_does_not_split_again()
    {
        Start();
        Complete(GameLevel.TempleOfLight, 100);

        Assert.Equal(FullRunEvent.None, Complete(GameLevel.TempleOfLight, 1));  // flicker
        Assert.Equal(FullRunEvent.None, Complete(GameLevel.TempleOfLight, 60)); // replayed
        Assert.Single(_timer.Splits);
    }

    [Fact]
    public void Finishes_on_the_last_level()
    {
        Start();

        Assert.Equal(FullRunEvent.Finished, Complete(GameLevel.XolotlsStronghold, 100));
        _clock.Advance(50);

        Assert.Equal(TimeSpan.FromSeconds(100), _timer.Time);
        Assert.True(_timer.LastAttempt?.Completed);
    }

    [Fact]
    public void Restarting_the_first_level_resets_and_keeps_the_attempt()
    {
        Start();
        Complete(GameLevel.TempleOfLight, 100);

        Assert.Equal(FullRunEvent.Reset, Step(FirstLevelLoading, GameState.InLoadScreen));
        Assert.Equal(FullRunStatus.Idle, _timer.Status);
        Assert.False(_timer.LastAttempt?.Completed);
        Assert.Single(_timer.LastAttempt!.Splits);
    }

    [Fact]
    public async Task Compares_with_the_personal_best_from_before_the_run()
    {
        var history = FullRunRecorder.OpenHistory(Path.Combine(_directory, "fullruns.jsonl"), e => Assert.Fail(e.Message));
        var recorder = new FullRunRecorder(history, new Runner("me", "Name"), _clock);

        bool Run(double seconds)
        {
            Step(Menu);
            bool improved = false;
            foreach (var (game, state) in new[] { (FirstLevelLoading, GameState.InLoadScreen), (FirstLevel, GameState.InLevel) })
                improved |= recorder.Observe(_timer, Step(game, state));

            improved |= recorder.Observe(_timer, Complete(GameLevel.XolotlsStronghold, seconds));
            _clock.Advance(20);
            return improved;
        }

        Assert.False(Run(100)); // first completion
        Assert.True(Run(90));
        Assert.Equal(100_000, recorder.Comparison?.TimeMilliseconds); // not the run just finished
        Assert.False(Run(95));
        Assert.Equal(90_000, recorder.Comparison?.TimeMilliseconds);
        Assert.Equal(TimeSpan.FromSeconds(90), recorder.PersonalBest(PlayerMode.Solo)?.SplitTime(GameLevel.XolotlsStronghold));
        Assert.Null(recorder.PersonalBest(PlayerMode.Coop));

        await history.Completion; // before the folder is deleted
        var reopened = FullRunRecorder.OpenHistory(Path.Combine(_directory, "fullruns.jsonl"), e => Assert.Fail(e.Message));
        await reopened.Completion;
        Assert.Equal(3, reopened.Entries.Count);
    }

    [Theory]
    [InlineData(1250, "+1.250")]
    [InlineData(-480, "-0.480")]
    [InlineData(-61_000, "-1:01.000")]
    public void Formats_differences(int milliseconds, string expected) =>
        Assert.Equal(expected, TimeSpan.FromMilliseconds(milliseconds).ToDifferenceString());
}
