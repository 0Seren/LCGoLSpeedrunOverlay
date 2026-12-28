using LCGoL.Core.Timing;

namespace LCGoL.Core.Display;

/// <param name="Time">When the split was reached. Null if it has not been, or was skipped.</param>
/// <param name="Target">When the run compared with reached it.</param>
public readonly record struct RunRow(string Name, TimeSpan? Time, TimeSpan? Target);

/// <summary>
/// What the splits strip shows, whoever is timing the run: the overlay's own timer or LiveSplit.
/// </summary>
public sealed record RunView
{
    /// <summary>How many splits the strip has room for.</summary>
    public const int Columns = 4;

    private const int CompletedShown = 2; // while there are enough splits still to come

    public FullRunStatus Status { get; init; }

    /// <summary>The splits around the current one, at most <see cref="Columns"/>.</summary>
    public IReadOnlyList<RunRow> Rows { get; init; } = [];

    /// <summary>How many of <see cref="Rows"/> are behind the runner. The next one is being played.</summary>
    public int Completed { get; init; }

    public TimeSpan Time { get; init; }

    /// <summary>Time since the last split.</summary>
    public TimeSpan CurrentSplitTime { get; init; }

    public bool IsValid { get; init; } = true;

    /// <summary>Whether the time is moving: not while loading, paused or over.</summary>
    public bool IsTicking { get; init; }

    /// <summary>The first split to show.</summary>
    public static int FirstShown(int completed, int total) =>
        Math.Max(0, Math.Min(completed - CompletedShown, total - Columns));
}
