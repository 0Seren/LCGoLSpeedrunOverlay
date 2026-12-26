using LCGoL.Core.Game;

namespace LCGoL.Core.Leaderboards;

/// <summary>A level that has just been completed.</summary>
/// <param name="Result">The run that completed it, or null if it was not timed from its start.</param>
public sealed record CompletedLevel(GameLevel Level, int Players, RunResult? Result);

/// <summary>
/// Decides which boards are up. The completed level's goes up on the Level Complete screen and the coming
/// level's joins it; loading a level from its start, from the menu say, shows the coming level's alone.
/// All come down once the load has finished.
/// </summary>
public sealed class ResultsScreen
{
    // A level loaded from its start has no time on it yet, unlike a load part way through or after a death.
    private static readonly TimeSpan FreshLevelGameTime = TimeSpan.FromSeconds(1);

    private GameState _previousState = GameState.Other;

    public CompletedLevel? Completed { get; private set; }

    /// <summary>
    /// The level about to be played, or <see cref="GameLevel.None"/> if there is no board for it. On the Level
    /// Complete screen this is the one that follows; the load then says which was really chosen.
    /// </summary>
    public GameLevel Upcoming { get; private set; } = GameLevel.None;

    /// <summary>How many are playing, which decides the boards.</summary>
    public int Players { get; private set; }

    public bool IsUp => Completed is not null || Upcoming != GameLevel.None;

    /// <param name="finished">The run recorded on this update, if one was.</param>
    public void Update(GameState state, in GameSnapshot game, RunResult? finished)
    {
        var previousState = _previousState;
        _previousState = state;
        bool known = game.Level <= GameLevel.XolotlsStronghold;

        if (state == GameState.InEndScreen)
        {
            if (previousState != GameState.InEndScreen && known)
            {
                Completed = new(game.Level, game.PlayerCount, finished);
                Players = game.PlayerCount;
                Upcoming = game.Level < GameLevel.XolotlsStronghold ? game.Level + 1 : GameLevel.None;
            }

            return;
        }

        bool loadFinished = previousState == GameState.InLoadScreen && state != GameState.InLoadScreen;

        // Play can also carry on with no load, or one too short to be seen.
        if (loadFinished || state is GameState.InLevel or GameState.InMainMenu)
        {
            Completed = null;
            Upcoming = GameLevel.None;
        }
        else if (state == GameState.InLoadScreen && known
                 && (Completed is not null || game.GameTime < FreshLevelGameTime))
        {
            // Replaying the completed level: its board is already up.
            Upcoming = game.Level == Completed?.Level ? GameLevel.None : game.Level;
            Players = game.PlayerCount;
        }
    }
}
