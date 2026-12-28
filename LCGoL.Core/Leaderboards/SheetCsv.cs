using System.Globalization;
using System.Text;
using LCGoL.Core.Formatting;
using LCGoL.Core.Game;

namespace LCGoL.Core.Leaderboards;

/// <summary>
/// Reads the leaderboard sheet saved as CSV. The first row names the columns, in any order: Level, Time and
/// Runner are needed; Mode, Category, SteamID, Date and Video are optional.
/// </summary>
public static class SheetCsv
{
    /// <param name="local">A row without a SteamID but with this runner's name is taken to be theirs.</param>
    /// <exception cref="FormatException">This is not the leaderboard sheet.</exception>
    public static IReadOnlyList<RunRecord> Parse(string csv, Runner local, Action<string> onBadRow)
    {
        var rows = Rows(csv).GetEnumerator();
        if (!rows.MoveNext())
            throw new FormatException("The leaderboard is empty.");

        var columns = rows.Current.Select(name => name.Trim().ToUpperInvariant()).ToList();
        int level = columns.IndexOf("LEVEL"), time = columns.IndexOf("TIME"), name = columns.IndexOf("RUNNER");
        if (level < 0 || time < 0 || name < 0)
            throw new FormatException("The leaderboard needs Level, Time and Runner columns. Is the sheet public?");

        int mode = columns.IndexOf("MODE"), category = columns.IndexOf("CATEGORY"), id = columns.IndexOf("STEAMID"),
            date = columns.IndexOf("DATE"), video = columns.IndexOf("VIDEO");

        var runs = new List<RunRecord>();
        for (int number = 2; rows.MoveNext(); number++)
        {
            var row = rows.Current;
            string Cell(int column) => column >= 0 && column < row.Count ? row[column].Trim() : "";

            if (row.All(string.IsNullOrWhiteSpace))
                continue;

            if (!TryParseLevel(Cell(level), out var runLevel) || !TimeFormat.TryParse(Cell(time), out var runTime)
                || !TryParseMode(Cell(mode), out var runMode) || !TryParseCategory(Cell(category), out var runCategory)
                || Cell(name).Length == 0)
            {
                onBadRow($"Row {number} of the leaderboard was not understood.");
                continue;
            }

            string runnerName = Cell(name);
            string runnerId = Cell(id) is { Length: > 0 } steamId ? steamId
                : runnerName.Equals(local.Name, StringComparison.OrdinalIgnoreCase) ? local.Id
                : $"name:{runnerName.ToUpperInvariant()}";

            runs.Add(new RunRecord
            {
                Level = runLevel,
                Mode = runMode,
                Category = runCategory,
                TimeMilliseconds = (long)runTime.TotalMilliseconds,
                Date = DateTimeOffset.TryParse(Cell(date), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
                    out var when) ? when : default,
                RunnerId = runnerId,
                RunnerName = runnerName,
                IsValid = true,
                VideoUrl = Cell(video) is { Length: > 0 } url ? url : null,
            });
        }

        return runs;
    }

    /// <summary>A level's name, ignoring case and punctuation, or its number from 1 to 14.</summary>
    private static bool TryParseLevel(string text, out GameLevel level)
    {
        if (int.TryParse(text, out int number))
        {
            level = (GameLevel)(number - 1);
            return number is >= 1 and <= (int)GameLevel.XolotlsStronghold + 1;
        }

        string wanted = Letters(text);
        for (level = GameLevel.TempleOfLight; level <= GameLevel.XolotlsStronghold; level++)
        {
            if (wanted == Letters(level.FullName()) || wanted == Letters(level.ShortName()))
                return true;
        }

        return false;
    }

    private static bool TryParseMode(string text, out PlayerMode mode)
    {
        mode = Letters(text) == "COOP" ? PlayerMode.Coop : PlayerMode.Solo;
        return Letters(text) is "" or "SOLO" or "COOP";
    }

    private static bool TryParseCategory(string text, out RunCategory category)
    {
        category = Letters(text) == "ALLREWARDS" ? RunCategory.AllRewards : RunCategory.AnyPercent;
        return Letters(text) is "" or "ANY" or "ALLREWARDS";
    }

    private static string Letters(string text) =>
        string.Concat(text.Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static IEnumerable<List<string>> Rows(string csv)
    {
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;

        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (quoted)
            {
                if (c != '"')
                    cell.Append(c);
                else if (i + 1 < csv.Length && csv[i + 1] == '"')
                    cell.Append(csv[++i]);
                else
                    quoted = false;
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c is ',' or '\n')
            {
                row.Add(cell.ToString());
                cell.Clear();
                if (c == '\n')
                {
                    yield return row;
                    row = [];
                }
            }
            else if (c != '\r')
            {
                cell.Append(c);
            }
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            yield return row;
        }
    }
}
