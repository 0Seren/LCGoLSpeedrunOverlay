namespace LCGoL.Core.Game;

/// <summary>
/// Works out what the game is doing from successive snapshots. The load detection matches
/// https://github.com/fatalis/LiveSplit.LaraCroftGoL.
/// </summary>
/// <remarks>
/// Loads are detected from values changing, and a load is remembered until its end is seen. Updating
/// more than once per frame is therefore harmless, which matters because the game has been seen ending two scenes per frame.
/// </remarks>
public sealed class GameStateTracker
{
    private const int InLevelMenuIndicator = 14; // Observed during play. The other values are unknown.

    private GameSnapshot _previous;

    public GameState State { get; private set; } = GameState.Other;

    /// <summary>
    /// Whether the game is loading. In co-op that can be before <see cref="State"/> says so, if the end screen's
    /// flag is still up.
    /// </summary>
    public bool IsLoading { get; private set; }

    /// <returns>True if <see cref="State"/> changed.</returns>
    public bool Update(in GameSnapshot current)
    {
        GameState next = Classify(_previous, current);
        _previous = current;

        bool changed = next != State;
        State = next;
        return changed;
    }

    private GameState Classify(in GameSnapshot previous, in GameSnapshot current)
    {
        // Followed on the end screen too, because a load is only noticed as it starts.
        IsLoading = IsLoading ? !LoadFinished(previous, current) : LoadStarted(previous, current);
        if (current.IsOnEndScreen)
            return GameState.InEndScreen;

        if (IsLoading)
            return GameState.InLoadScreen;

        if (!current.HasControl)
            return GameState.InCutscene;

        if (string.IsNullOrWhiteSpace(current.AreaCode))
            return GameState.InMainMenu;

        return current.MenuIndicator == InLevelMenuIndicator ? GameState.InLevel : GameState.Other;
    }

    private static bool LoadStarted(in GameSnapshot previous, in GameSnapshot current) => current.PlayerCount switch
    {
        1 => current.SinglePlayerLoading == 1 && previous.SinglePlayerLoading != 1 && !current.IsOnEndScreen,
        > 1 => (current.CoopLoading == 2 && previous.CoopLoading == 7)              // new game
               || (current.CoopDeathLoading == 1 && previous.CoopDeathLoading == 0) // death
               || (current.CoopLoading == 2 && previous.CoopLoading == 1),          // level change
        _ => false,
    };

    private static bool LoadFinished(in GameSnapshot previous, in GameSnapshot current) => current.PlayerCount switch
    {
        1 => current.SinglePlayerLoading != 1 && previous.SinglePlayerLoading == 1,
        > 1 => current.CoopLoading == 1 && previous.CoopLoading == 3,
        _ => false,
    };
}
