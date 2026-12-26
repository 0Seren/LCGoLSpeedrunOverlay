using LCGoL.Core.Game;

namespace LCGoL.Core.Leaderboards;

/// <summary>A level that has just been completed.</summary>
/// <param name="Result">The run that completed it, or null if it was not timed from its start.</param>
public sealed record CompletedLevel(GameLevel Level, int Players, RunResult? Result)
{
    /// <summary>The level the game plays after this one, or <see cref="GameLevel.None"/> after the last.</summary>
    public GameLevel NextLevel => Level < GameLevel.XolotlsStronghold ? Level + 1 : GameLevel.None;
}

/// <summary>
/// Decides when the boards for a completed level are up: from the Level Complete screen until the next
/// load has finished.
/// </summary>
public sealed class ResultsScreen
{
    private GameState _previousState = GameState.Other;

    /// <summary>What to show boards for, or null when they are not up.</summary>
    public CompletedLevel? Completed { get; private set; }

    /// <param name="finished">The run recorded on this update, if one was.</param>
    public void Update(GameState state, in GameSnapshot game, RunResult? finished)
    {
        var previousState = _previousState;
        _previousState = state;

        if (state == GameState.InEndScreen)
        {
            if (previousState != GameState.InEndScreen && game.Level <= GameLevel.XolotlsStronghold)
                Completed = new(game.Level, game.PlayerCount, finished);

            return;
        }

        bool loadFinished = previousState == GameState.InLoadScreen && state != GameState.InLoadScreen;

        // Play can also carry on with no load, or one too short to be seen.
        if (loadFinished || state is GameState.InLevel or GameState.InMainMenu)
            Completed = null;
    }
}
