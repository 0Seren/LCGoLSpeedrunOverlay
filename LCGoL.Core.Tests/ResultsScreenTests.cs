using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;

namespace LCGoL.Core.Tests;

public class ResultsScreenTests
{
    private readonly ResultsScreen _screen = new();

    private void Update(GameState state, GameLevel level = GameLevel.SpiderTomb) =>
        _screen.Update(state, new GameSnapshot { Level = level, PlayerCount = 1 }, null);

    [Fact]
    public void StaysUpFromTheEndScreenUntilTheNextLevelHasLoaded()
    {
        Update(GameState.InEndScreen);
        Update(GameState.Other);
        Update(GameState.InLoadScreen, GameLevel.TheSummoning);

        Assert.Equal(GameLevel.SpiderTomb, _screen.Completed?.Level);
        Assert.Equal(GameLevel.TheSummoning, _screen.Completed?.NextLevel);

        Update(GameState.InCutscene, GameLevel.TheSummoning);

        Assert.Null(_screen.Completed);
    }

    [Theory]
    [InlineData(GameState.InMainMenu)]
    [InlineData(GameState.InLevel)]
    public void IsTakenDownWithoutALoad(GameState state)
    {
        Update(GameState.InEndScreen);
        Update(state);

        Assert.Null(_screen.Completed);
    }

    [Fact]
    public void HasNoNextLevelAfterTheLast()
    {
        Update(GameState.InEndScreen, GameLevel.XolotlsStronghold);

        Assert.Equal(GameLevel.None, _screen.Completed?.NextLevel);
    }
}
