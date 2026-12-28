using LCGoL.Core.Game;

namespace LCGoL.Core.Tests;

public class GameStateTrackerTests
{
    private static readonly GameSnapshot Playing = new()
    {
        AreaCode = "alc_1_it_beginning",
        PlayerCount = 1,
        HasControl = true,
        MenuIndicator = 14,
    };

    private static GameState After(params GameSnapshot[] snapshots)
    {
        var tracker = new GameStateTracker();
        foreach (var snapshot in snapshots)
            tracker.Update(snapshot);

        return tracker.State;
    }

    [Fact]
    public void Play_is_in_level() => Assert.Equal(GameState.InLevel, After(Playing));

    [Fact]
    public void Losing_control_is_a_cutscene() =>
        Assert.Equal(GameState.InCutscene, After(Playing with { HasControl = false }));

    [Fact]
    public void No_area_is_the_main_menu() =>
        Assert.Equal(GameState.InMainMenu, After(Playing with { AreaCode = "" }));

    [Fact]
    public void End_screen_wins_over_everything() =>
        Assert.Equal(GameState.InEndScreen, After(Playing with { IsOnEndScreen = true, SinglePlayerLoading = 1 }));

    [Fact]
    public void Solo_load_lasts_until_the_loading_value_leaves_one()
    {
        var loading = Playing with { SinglePlayerLoading = 1, HasControl = false };

        Assert.Equal(GameState.InLoadScreen, After(Playing, loading));
        // Polled again with nothing changed, as happens with two EndScenes per frame.
        Assert.Equal(GameState.InLoadScreen, After(Playing, loading, loading, loading));
        Assert.Equal(GameState.InLevel, After(Playing, loading, loading, Playing, Playing));
    }

    [Fact]
    public void Coop_load_that_starts_on_the_end_screen_is_noticed()
    {
        var tracker = new GameStateTracker();
        var finished = Playing with { PlayerCount = 2, CoopLoading = 1, IsOnEndScreen = true };
        tracker.Update(finished);
        Assert.False(tracker.IsLoading);

        tracker.Update(finished with { CoopLoading = 2 });
        Assert.True(tracker.IsLoading);
        Assert.Equal(GameState.InEndScreen, tracker.State);

        var loading = finished with { CoopLoading = 2, IsOnEndScreen = false };
        tracker.Update(loading);
        Assert.Equal(GameState.InLoadScreen, tracker.State);

        tracker.Update(loading with { CoopLoading = 3 });
        tracker.Update(loading with { CoopLoading = 1 });
        Assert.False(tracker.IsLoading);
        Assert.Equal(GameState.InLevel, tracker.State);
    }

    [Theory]
    [InlineData(7, 2, 0, 0)] // new game
    [InlineData(1, 2, 0, 0)] // level change
    [InlineData(1, 1, 0, 1)] // death
    public void Coop_load_starts(byte loadingBefore, byte loadingAfter, byte deathBefore, byte deathAfter)
    {
        var before = Playing with { PlayerCount = 2, CoopLoading = loadingBefore, CoopDeathLoading = deathBefore };
        var after = before with { CoopLoading = loadingAfter, CoopDeathLoading = deathAfter };

        Assert.Equal(GameState.InLoadScreen, After(before, after, after));
    }

    [Fact]
    public void Coop_load_ends_when_loading_goes_from_three_to_one()
    {
        var coop = Playing with { PlayerCount = 2, CoopLoading = 1 };

        Assert.Equal(GameState.InLevel,
            After(coop, coop with { CoopLoading = 2 }, coop with { CoopLoading = 3 }, coop));
    }

    [Theory]
    [InlineData(1, 60, true)]
    [InlineData(1, 59, true)]
    [InlineData(1, 144, false)]
    [InlineData(0, 60, false)]
    public void Display_settings_need_vsync_at_sixty(int interval, int refreshRate, bool valid) =>
        Assert.Equal(valid, new GameSnapshot { PresentationInterval = interval, RefreshRate = refreshRate }.HasValidDisplaySettings);
}
