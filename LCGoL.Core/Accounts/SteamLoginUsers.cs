using System.Text.RegularExpressions;

namespace LCGoL.Core.Accounts;

/// <summary>Reads display names from Steam's config\loginusers.vdf.</summary>
public static partial class SteamLoginUsers
{
    private const long FirstSteamId = 76561197960265728;

    /// <summary>Converts the account number Steam keeps in the registry to a SteamID.</summary>
    public static long ToSteamId(uint accountId) => FirstSteamId + accountId;

    /// <summary>The display name (not the login name) of a user, or null if the file does not list them.</summary>
    public static string? FindDisplayName(string vdf, long steamId)
    {
        foreach (Match user in UserBlock().Matches(vdf))
        {
            if (user.Groups["id"].Value != steamId.ToString())
                continue;

            var name = DisplayName().Match(user.Groups["body"].Value);
            return name.Success ? name.Groups["name"].Value.Replace("\\\"", "\"").Replace(@"\\", @"\") : null;
        }

        return null;
    }

    // "<id>" { ...quoted keys and values... }
    [GeneratedRegex("""
        "(?<id>\d{17})"\s*\{(?<body>(?:\s*"(?:\\.|[^"\\])*"\s*"(?:\\.|[^"\\])*")*)\s*\}
        """)]
    private static partial Regex UserBlock();

    [GeneratedRegex("""
        "PersonaName"\s*"(?<name>(?:\\.|[^"\\])*)"
        """, RegexOptions.IgnoreCase)]
    private static partial Regex DisplayName();
}
