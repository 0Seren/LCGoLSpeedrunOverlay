namespace LCGoL.Core.Leaderboards;

/// <summary>Somewhere leaderboard entries come from.</summary>
public interface ILeaderboardSource
{
    /// <summary>
    /// What the source holds right now. This is read every frame, so it must return at once: a source
    /// loads and refreshes in the background and then swaps in a new list, never changing one it has
    /// already returned.
    /// </summary>
    IReadOnlyList<RunRecord> Entries { get; }
}
