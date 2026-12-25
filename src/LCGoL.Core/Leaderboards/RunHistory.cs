namespace LCGoL.Core.Leaderboards;

/// <summary>Every finished level attempt on this PC.</summary>
public sealed class RunHistory(string path, Action<Exception> onError)
    : JsonLinesStore<RunRecord>(path, RunJson.Default.RunRecord, onError), ILeaderboardSource;
