using LCGoL.Core.Game;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Tests;

public class LevelTimerTests
{
    private static readonly GameSnapshot Fresh = new()
    {
        Level = GameLevel.ForgottenGate,
        PresentationInterval = 1,
        RefreshRate = 60,
    };

    private static readonly GameSnapshot MidLevel = Fresh with { GameTime = TimeSpan.FromSeconds(30) };

    private readonly ManualClock _clock = new();
    private readonly LevelTimer _timer;

    public LevelTimerTests() => _timer = new LevelTimer(_clock);

    private LevelTimerEvent StartLevel()
    {
        _timer.Update(GameState.InLoadScreen, Fresh);
        return _timer.Update(GameState.InLevel, Fresh);
    }

    [Fact]
    public void Times_from_load_to_end_screen()
    {
        Assert.Equal(LevelTimerEvent.Started, StartLevel());
        _clock.Advance(10);
        _timer.Update(GameState.InCutscene, MidLevel); // cutscenes count
        _clock.Advance(5);

        Assert.Equal(LevelTimerEvent.Finished, _timer.Update(GameState.InEndScreen, MidLevel));
        _clock.Advance(100);

        Assert.Equal(TimeSpan.FromSeconds(15), _timer.Time);
        Assert.Equal(GameLevel.ForgottenGate, _timer.Level);
        Assert.True(_timer.IsValid);
    }

    [Fact]
    public void Does_not_count_loads_during_the_level()
    {
        StartLevel();
        _clock.Advance(10);
        _timer.Update(GameState.InLoadScreen, MidLevel);
        _clock.Advance(7);

        Assert.Equal(LevelTimerEvent.None, _timer.Update(GameState.InLevel, MidLevel));
        _clock.Advance(2);

        Assert.Equal(TimeSpan.FromSeconds(12), _timer.Time);
    }

    [Fact]
    public void Restarting_the_level_starts_again()
    {
        StartLevel();
        _clock.Advance(10);

        Assert.Equal(LevelTimerEvent.Started, StartLevel());
        _clock.Advance(3);

        Assert.Equal(TimeSpan.FromSeconds(3), _timer.Time);
    }

    [Fact]
    public void Quitting_to_the_menu_cancels()
    {
        StartLevel();

        Assert.Equal(LevelTimerEvent.Cancelled, _timer.Update(GameState.InMainMenu, MidLevel));
        Assert.Equal(LevelTimerStatus.Idle, _timer.Status);
    }

    [Fact]
    public void Does_not_start_when_attached_part_way_through_a_level()
    {
        _timer.Update(GameState.InLevel, MidLevel);
        _timer.Update(GameState.InEndScreen, MidLevel);

        Assert.Equal(LevelTimerStatus.Idle, _timer.Status);
    }

    [Fact]
    public void The_first_level_starts_when_the_game_timer_does()
    {
        var waiting = Fresh with { Level = GameLevel.TempleOfLight, AreaCode = RunRules.FirstAreaCode };
        var counting = waiting with { GameTime = TimeSpan.FromMilliseconds(16) };

        _timer.Update(GameState.InLoadScreen, waiting);
        Assert.Equal(LevelTimerEvent.None, _timer.Update(GameState.InCutscene, waiting)); // loaded, not counting
        _clock.Advance(20);

        Assert.Equal(LevelTimerEvent.Started, _timer.Update(GameState.InLevel, counting));
        _clock.Advance(3);
        Assert.Equal(TimeSpan.FromSeconds(3), _timer.Time);

        Assert.Equal(LevelTimerEvent.Cancelled, _timer.Update(GameState.InLoadScreen, waiting)); // restarted
    }

    [Fact]
    public void An_invalidated_attempt_stays_invalid()
    {
        StartLevel();
        _timer.Invalidate();
        _timer.Update(GameState.InLevel, MidLevel);

        Assert.False(_timer.IsValid);
    }

    [Fact]
    public void Bad_display_settings_invalidate_the_attempt_until_the_next_one()
    {
        StartLevel();
        _timer.Update(GameState.InLevel, MidLevel with { RefreshRate = 144 });
        _timer.Update(GameState.InLevel, MidLevel);
        Assert.False(_timer.IsValid);

        StartLevel();
        Assert.True(_timer.IsValid);
    }
}
