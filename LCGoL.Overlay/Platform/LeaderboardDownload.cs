using System.Text.RegularExpressions;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// Gets the leaderboard sheet as CSV. A <c>leaderboard.csv</c> in the data folder is used instead of the
/// sheet, for trying things out.
/// </summary>
internal sealed partial class LeaderboardDownload(string dataDirectory, Func<string?> address)
{
    /// <summary>The community's sheet.</summary>
    private const string Sheet =
        "https://docs.google.com/spreadsheets/d/1EQITCJoByBHz0XxfQKUQmlRIayKLuaMuXCEFHKmWPpU/edit";

    private readonly Lazy<HttpClient> _client = new(() => new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(15),
        MaxResponseContentBufferSize = 4 * 1024 * 1024,
    });

    private string TestFile => Path.Combine(dataDirectory, "leaderboard.csv");

    /// <summary>Where to keep the last good copy. Trying things out must not overwrite the sheet's.</summary>
    public string CachePath => Path.Combine(dataDirectory,
        File.Exists(TestFile) ? "leaderboard-test-cache.csv" : "leaderboard-cache.csv");

    public async Task<string?> Fetch()
    {
        var local = TestFile;
        if (File.Exists(local))
            return await File.ReadAllTextAsync(local);

        var url = address() is { Length: > 0 } chosen ? chosen : Sheet;
        if (url.Length == 0)
            return null;

        return await _client.Value.GetStringAsync(AsCsv(url));
    }

    /// <summary>Turns the address of a Google Sheet, as copied from the browser, into its CSV download.</summary>
    private static Uri AsCsv(string url)
    {
        var sheet = SheetAddress().Match(url);
        if (sheet.Success)
        {
            var tab = TabId().Match(url);
            url = $"https://docs.google.com/spreadsheets/d/{sheet.Groups[1].Value}/export?format=csv" +
                  (tab.Success ? $"&gid={tab.Groups[1].Value}" : "");
        }

        var address = new Uri(url);
        return address.Scheme == Uri.UriSchemeHttps
            ? address
            : throw new FormatException("The leaderboard address must start with https://.");
    }

    [GeneratedRegex(@"^https://docs\.google\.com/spreadsheets/d/([\w-]+)")]
    private static partial Regex SheetAddress();

    [GeneratedRegex(@"[#&?]gid=(\d+)")]
    private static partial Regex TabId();
}
