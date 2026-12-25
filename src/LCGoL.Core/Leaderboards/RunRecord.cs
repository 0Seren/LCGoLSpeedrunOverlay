using LCGoL.Core.Game;

namespace LCGoL.Core.Leaderboards;

public enum PlayerMode
{
    Solo,
    Coop,
}

public enum RunCategory
{
    AnyPercent,
    AllRewards,
}

/// <summary>Runs are only comparable when they are on the same board.</summary>
public readonly record struct Board(GameLevel Level, PlayerMode Mode, RunCategory Category);

/// <param name="Id">Stable across name changes: the SteamID.</param>
public sealed record Runner(string Id, string Name);

/// <summary>One finished attempt at a level.</summary>
public sealed record RunRecord
{
    public required GameLevel Level { get; init; }
    public required PlayerMode Mode { get; init; }
    public required RunCategory Category { get; init; }
    public required long TimeMilliseconds { get; init; }
    public required DateTimeOffset Date { get; init; }
    public required string RunnerId { get; init; }
    public required string RunnerName { get; init; }

    /// <summary>False if the display settings broke the speedrun rules. Kept as history, never ranked.</summary>
    public required bool IsValid { get; init; }

    /// <summary>Entries without a video are unverified.</summary>
    public string? VideoUrl { get; init; }

    public TimeSpan Time => TimeSpan.FromMilliseconds(TimeMilliseconds);

    public Board Board => new(Level, Mode, Category);
}
