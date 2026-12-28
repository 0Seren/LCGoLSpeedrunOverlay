using LCGoL.Core.Game;

namespace LCGoL.Core.Formatting;

public static class LevelNames
{
    private const int LongestShortName = 14; // What a column has room for.

    public static string FullName(this GameLevel level) => level switch
    {
        GameLevel.TempleOfLight => "Temple of Light",
        GameLevel.TempleGrounds => "Temple Grounds",
        GameLevel.SpiderTomb => "Spider Tomb",
        GameLevel.TheSummoning => "The Summoning",
        GameLevel.ForgottenGate => "Forgotten Gate",
        GameLevel.ToxicSwamp => "Toxic Swamp",
        GameLevel.FloodedPassage => "Flooded Passage",
        GameLevel.TheJawsOfDeath => "The Jaws of Death",
        GameLevel.TwistingBridge => "Twisting Bridge",
        GameLevel.FieryDepths => "Fiery Depths",
        GameLevel.BellyOfTheBeast => "Belly of the Beast",
        GameLevel.StrongholdPassage => "Stronghold Passage",
        GameLevel.TheMirrorsWake => "The Mirror's Wake",
        GameLevel.XolotlsStronghold => "Xolotl's Stronghold",
        _ => "-",
    };

    /// <summary>A name short enough for a split column.</summary>
    public static string ShortName(this GameLevel level) => level switch
    {
        GameLevel.TempleOfLight => "Light",
        GameLevel.TempleGrounds => "Grounds",
        GameLevel.SpiderTomb => "Spider",
        GameLevel.TheSummoning => "Summoning",
        GameLevel.ForgottenGate => "Gate",
        GameLevel.ToxicSwamp => "Swamp",
        GameLevel.FloodedPassage => "Flooded",
        GameLevel.TheJawsOfDeath => "Jaws",
        GameLevel.TwistingBridge => "Bridge",
        GameLevel.FieryDepths => "Depths",
        GameLevel.BellyOfTheBeast => "Belly",
        GameLevel.StrongholdPassage => "Passage",
        GameLevel.TheMirrorsWake => "Mirror",
        GameLevel.XolotlsStronghold => "Xolotl",
        _ => "-",
    };

    /// <summary>
    /// The same for a split named by the runner in LiveSplit: the level's short name if it is a level, or
    /// as much of the name as fits.
    /// </summary>
    public static string ShortSplitName(string name)
    {
        // LiveSplit marks subsplits with a leading "-", and the last of a group with "{Group} ".
        int groupEnd = name.StartsWith("{", StringComparison.Ordinal) ? name.IndexOf('}') : -1;
        name = name.Substring(groupEnd + 1).TrimStart('-').Trim();

        for (var level = GameLevel.TempleOfLight; level <= GameLevel.XolotlsStronghold; level++)
        {
            if (string.Equals(name, level.FullName(), StringComparison.OrdinalIgnoreCase))
                return level.ShortName();
        }

        return name.Length <= LongestShortName ? name : name.Substring(0, LongestShortName - 1) + ".";
    }
}
