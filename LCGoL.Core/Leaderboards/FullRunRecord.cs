using LCGoL.Core.Game;

namespace LCGoL.Core.Leaderboards;

public sealed record SplitRecord(GameLevel Level, long TimeMilliseconds);

/// <summary>A full game run that was completed, or given up after at least one level.</summary>
public sealed record FullRunRecord
{
    public required PlayerMode Mode { get; init; }
    public required RunCategory Category { get; init; }
    public required long TimeMilliseconds { get; init; }
    public required DateTimeOffset Date { get; init; }
    public required string RunnerId { get; init; }
    public required string RunnerName { get; init; }
    public required bool Completed { get; init; }
    public required bool IsValid { get; init; }
    public required IReadOnlyList<SplitRecord> Splits { get; init; }
    public string? VideoUrl { get; init; }

    public TimeSpan? SplitTime(GameLevel level)
    {
        foreach (var split in Splits)
        {
            if (split.Level == level)
                return TimeSpan.FromMilliseconds(split.TimeMilliseconds);
        }

        return null;
    }
}
