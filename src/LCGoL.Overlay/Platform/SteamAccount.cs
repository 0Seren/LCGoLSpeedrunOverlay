using LCGoL.Core.Accounts;
using LCGoL.Core.Leaderboards;
using LCGoL.Overlay.Diagnostics;
using Microsoft.Win32;

namespace LCGoL.Overlay.Platform;

/// <summary>Who is signed in to Steam, so that people sharing a PC keep separate times.</summary>
internal static class SteamAccount
{
    private const string SteamKey = @"HKEY_CURRENT_USER\Software\Valve\Steam";

    public static Runner CurrentRunner()
    {
        var unknown = new Runner("local", "Player");
        try
        {
            if (Registry.GetValue(SteamKey + @"\ActiveProcess", "ActiveUser", null) is not int account || account == 0)
                return unknown;

            long steamId = SteamLoginUsers.ToSteamId(unchecked((uint)account));
            string? name = null;
            if (Registry.GetValue(SteamKey, "SteamPath", null) is string steam)
            {
                var users = Path.Combine(steam, "config", "loginusers.vdf");
                if (File.Exists(users))
                    name = SteamLoginUsers.FindDisplayName(File.ReadAllText(users), steamId);
            }

            return new Runner(steamId.ToString(), name ?? unknown.Name);
        }
        catch (Exception e)
        {
            Log.Write($"Could not read the Steam account: {e.Message}");
            return unknown;
        }
    }
}
