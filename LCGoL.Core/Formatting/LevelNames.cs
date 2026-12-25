using LCGoL.Core.Game;

namespace LCGoL.Core.Formatting;

public static class LevelNames
{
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
}
