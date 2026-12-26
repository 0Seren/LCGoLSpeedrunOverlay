using LCGoL.Core.Game;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Leaderboards;

/// <param name="PreviousBest">The best time before this run, if there was one.</param>
public sealed record RunResult(RunRecord Run, TimeSpan? PreviousBest)
{
    /// <summary>A valid run that beat an earlier one. A first completion is not counted.</summary>
    public bool IsImprovement => Run.IsValid && PreviousBest is { } previous && Run.Time < previous;
}

/// <summary>Saves finished attempts and answers what the runner's best is.</summary>
public sealed class RunRecorder(
    RunHistory history, Runner runner, TimeProvider clock, ILeaderboardSource? published = null)
{
    // Telling an All Rewards attempt apart needs a setting that does not exist yet.
    private const RunCategory Category = RunCategory.AnyPercent;

    public RunResult? LastResult { get; private set; }

    public string RunnerId => runner.Id;

    /// <summary>
    /// The published runs, with this runner's best on this PC added where it beats what has been published.
    /// </summary>
    public IReadOnlyList<Standing> Standings(GameLevel level, int players)
    {
        var board = BoardFor(level, players);
        var entries = published?.Entries ?? [];
        var local = Leaderboard.PersonalBest(history.Entries, board, runner.Id);
        var submitted = Leaderboard.PersonalBest(entries, board, runner.Id);
        if (local is null || (submitted is not null && submitted.TimeMilliseconds <= local.TimeMilliseconds))
            return Leaderboard.Standings(entries, board);

        return
        [
            .. Leaderboard.Standings([.. entries, local], board)
                .Select(standing => ReferenceEquals(standing.Run, local) ? standing with { Submitted = false } : standing),
        ];
    }

    public TimeSpan? PersonalBest(GameLevel level, int players) =>
        Leaderboard.PersonalBest(history.Entries, BoardFor(level, players), runner.Id)?.Time;

    public RunResult Record(LevelTimer timer)
    {
        var previous = PersonalBest(timer.Level, timer.Players);
        var board = BoardFor(timer.Level, timer.Players);
        var run = new RunRecord
        {
            Level = board.Level,
            Mode = board.Mode,
            Category = board.Category,
            TimeMilliseconds = (long)timer.Time.TotalMilliseconds,
            Date = clock.GetUtcNow(),
            RunnerId = runner.Id,
            RunnerName = runner.Name,
            IsValid = timer.IsValid,
        };

        history.Add(run);
        return LastResult = new RunResult(run, previous);
    }

    private static Board BoardFor(GameLevel level, int players) =>
        new(level, players > 1 ? PlayerMode.Coop : PlayerMode.Solo, Category);
}
