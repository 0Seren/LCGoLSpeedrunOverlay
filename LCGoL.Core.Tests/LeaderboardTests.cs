using LCGoL.Core.Accounts;
using LCGoL.Core.Game;
using LCGoL.Core.Leaderboards;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Tests;

public sealed class LeaderboardTests : IDisposable
{
    private static readonly Board SoloGate = new(GameLevel.ForgottenGate, PlayerMode.Solo, RunCategory.AnyPercent);

    private readonly string _directory = Directory.CreateTempSubdirectory("lcgol-tests").FullName;
    private readonly List<Exception> _errors = [];

    private string HistoryPath => Path.Combine(_directory, "runs.jsonl");

    public void Dispose() => Directory.Delete(_directory, true);

    private static RunRecord Run(long milliseconds, string runner = "me", bool valid = true,
        PlayerMode mode = PlayerMode.Solo) => new()
    {
        Level = GameLevel.ForgottenGate,
        Mode = mode,
        Category = RunCategory.AnyPercent,
        TimeMilliseconds = milliseconds,
        Date = DateTimeOffset.UnixEpoch,
        RunnerId = runner,
        RunnerName = "Name",
        IsValid = valid,
    };

    private async Task<RunHistory> Open()
    {
        var history = new RunHistory(HistoryPath, _errors.Add);
        await history.Completion;
        return history;
    }

    [Fact]
    public void Personal_best_ignores_invalid_runs_other_runners_and_other_boards()
    {
        RunRecord[] runs =
        [
            Run(5000), Run(4000), Run(1000, valid: false), Run(1000, runner: "other"),
            Run(1000, mode: PlayerMode.Coop),
        ];

        Assert.Equal(4000, Leaderboard.PersonalBest(runs, SoloGate, "me")?.TimeMilliseconds);
        Assert.Null(Leaderboard.PersonalBest(runs, SoloGate, "nobody"));
    }

    [Fact]
    public async Task History_survives_being_reopened()
    {
        var history = await Open();
        history.Add(Run(5000));
        history.Add(Run(4000));
        await history.Completion;

        var reopened = await Open();

        Assert.Equal(history.Entries, reopened.Entries);
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task A_damaged_line_does_not_lose_the_others()
    {
        var history = await Open();
        history.Add(Run(5000));
        await history.Completion;
        File.AppendAllText(HistoryPath, "{\"Level\":"); // a write cut short

        var damaged = await Open();
        damaged.Add(Run(4000));
        await damaged.Completion;

        Assert.Equal([5000, 4000], (await Open()).Entries.Select(run => run.TimeMilliseconds));
    }

    [Fact]
    public async Task Recorder_reports_only_real_improvements()
    {
        var history = await Open();
        var recorder = new RunRecorder(history, new Runner("me", "Name"), TimeProvider.System);

        RunResult Finish(int seconds, bool validSettings = true)
        {
            var clock = new ManualClock();
            var timer = new LevelTimer(clock);
            var game = new GameSnapshot
            {
                Level = GameLevel.ForgottenGate,
                PlayerCount = 1,
                PresentationInterval = 1,
                RefreshRate = validSettings ? 60 : 144,
            };
            timer.Update(GameState.InLoadScreen, game);
            timer.Update(GameState.InLevel, game);
            clock.Advance(seconds);
            timer.Update(GameState.InEndScreen, game);
            return recorder.Record(timer);
        }

        Assert.False(Finish(20).IsImprovement);                       // first completion
        Assert.False(Finish(25).IsImprovement);                       // slower
        Assert.False(Finish(10, validSettings: false).IsImprovement); // faster but not legal
        Assert.True(Finish(15).IsImprovement);
        Assert.Equal(TimeSpan.FromSeconds(15), recorder.PersonalBest(GameLevel.ForgottenGate, 1));
        await history.Completion; // before the folder is deleted
    }

    [Fact]
    public void Finds_the_steam_display_name_and_not_the_login_name()
    {
        const string vdf = """
            "users"
            {
                "76561197960265729"
                {
                    "AccountName"   "login_one"
                    "PersonaName"   "First"
                }
                "76561197960265730"
                {
                    "AccountName"   "login_two"
                    "PersonaName"   "Second {\"two\"}"
                }
            }
            """;

        Assert.Equal("Second {\"two\"}", SteamLoginUsers.FindDisplayName(vdf, SteamLoginUsers.ToSteamId(2)));
        Assert.Null(SteamLoginUsers.FindDisplayName(vdf, SteamLoginUsers.ToSteamId(3)));
    }
}
