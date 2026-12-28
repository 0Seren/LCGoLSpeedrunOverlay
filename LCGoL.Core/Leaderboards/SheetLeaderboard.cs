namespace LCGoL.Core.Leaderboards;

/// <summary>
/// The published leaderboard. It is only ever read: admins add runs to the sheet by hand. The last good copy
/// is kept in a file for when the sheet cannot be reached.
/// </summary>
/// <param name="fetch">Gets the sheet as CSV, or null if no sheet is set up.</param>
public sealed class SheetLeaderboard(
    Func<Task<string?>> fetch, string cachePath, Runner local, TimeProvider clock, Action<string> onProblem)
    : ILeaderboardSource
{
    private static readonly TimeSpan BetweenRefreshes = TimeSpan.FromMinutes(1);

    private volatile IReadOnlyList<RunRecord> _entries = [];
    private Task _refresh = Task.CompletedTask;
    private long? _refreshed;

    public IReadOnlyList<RunRecord> Entries => _entries;

    /// <summary>Completes once the last refresh asked for is done.</summary>
    public Task Completion => _refresh;

    /// <summary>Starts a refresh in the background, unless one is running or has only just run.</summary>
    public void Refresh()
    {
        if (!_refresh.IsCompleted || (_refreshed is { } last && clock.GetElapsedTime(last) < BetweenRefreshes))
            return;

        bool first = _refreshed is null;
        _refreshed = clock.GetTimestamp();
        _refresh = Task.Run(() => Load(first));
    }

    private async Task Load(bool first)
    {
        try
        {
            if (first && File.Exists(cachePath))
                _entries = SheetCsv.Parse(await File.ReadAllTextAsync(cachePath), local, _ => { });
        }
        catch (Exception e)
        {
            onProblem($"Saved leaderboard: {e.Message}");
        }

        try
        {
            if (await fetch() is not { } csv)
            {
                _entries = []; // A copy left from a sheet no longer in use.
                return;
            }

            _entries = SheetCsv.Parse(csv, local, onProblem);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(cachePath))!);
            await File.WriteAllTextAsync(cachePath, csv);
        }
        catch (Exception e)
        {
            onProblem($"Leaderboard: {e.Message}");
        }
    }
}
