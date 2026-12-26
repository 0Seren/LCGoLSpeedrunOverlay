using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;

namespace LCGoL.Core.Tests;

public class ResultsScreenTests
{
    private readonly ResultsScreen _screen = new();

    private void Update(GameState state, GameLevel level = GameLevel.SpiderTomb, double gameTime = 0) =>
        _screen.Update(state,
            new GameSnapshot { Level = level, PlayerCount = 1, GameTime = TimeSpan.FromSeconds(gameTime) }, null);

    [Fact]
    public void StaysUpFromTheEndScreenUntilTheNextLevelHasLoaded()
    {
        Update(GameState.InEndScreen);
        Update(GameState.Other);
        Update(GameState.InLoadScreen, GameLevel.TheSummoning);

        Assert.Equal(GameLevel.SpiderTomb, _screen.Completed?.Level);
        Assert.Equal(GameLevel.TheSummoning, _screen.Upcoming);

        Update(GameState.InCutscene, GameLevel.TheSummoning);

        Assert.False(_screen.IsUp);
    }

    [Fact]
    public void ReplayingTheLevelLeavesOnlyItsOwnBoard()
    {
        Update(GameState.InEndScreen);
        Update(GameState.InLoadScreen);

        Assert.Equal(GameLevel.SpiderTomb, _screen.Completed?.Level);
        Assert.Equal(GameLevel.None, _screen.Upcoming);
    }

    [Fact]
    public void ShowsTheLevelBeingLoadedFromTheMenu()
    {
        Update(GameState.InMainMenu);
        Update(GameState.InLoadScreen, GameLevel.FieryDepths);

        Assert.Null(_screen.Completed);
        Assert.Equal(GameLevel.FieryDepths, _screen.Upcoming);
    }

    [Fact]
    public void StaysDownForALoadPartWayThroughALevel()
    {
        Update(GameState.InLevel, gameTime: 154);
        Update(GameState.InLoadScreen, gameTime: 154);

        Assert.False(_screen.IsUp);
    }

    [Theory]
    [InlineData(GameState.InMainMenu)]
    [InlineData(GameState.InLevel)]
    public void IsTakenDownWithoutALoad(GameState state)
    {
        Update(GameState.InEndScreen);
        Update(state);

        Assert.False(_screen.IsUp);
    }

    [Fact]
    public void HasNoNextLevelAfterTheLast()
    {
        Update(GameState.InEndScreen, GameLevel.XolotlsStronghold);

        Assert.Equal(GameLevel.None, _screen.Upcoming);
    }
}
