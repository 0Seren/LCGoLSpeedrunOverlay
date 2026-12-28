using System.Globalization;
using LCGoL.Core.Formatting;

namespace LCGoL.Core.Leaderboards;

/// <summary>Writes a run the way the leaderboard sheet has it, for an admin to paste in.</summary>
public static class SheetRow
{
    /// <summary>The columns of docs/leaderboard-template.csv, with tabs between. The last, for the video, is empty.</summary>
    public static string For(RunRecord run) => string.Join("\t",
        run.Level.FullName(),
        run.Mode == PlayerMode.Coop ? "Co-op" : "Solo",
        run.Category == RunCategory.AllRewards ? "All Rewards" : "Any%",
        run.Time.ToTimerString(),
        run.RunnerName.Replace('\t', ' '),
        run.RunnerId,
        run.Date.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        "");
}
