namespace LCGoL.Core.Settings;

/// <summary>What the runner has chosen to see. Hidden things are still timed and saved.</summary>
public sealed record OverlaySettings
{
    public bool ShowLevelTime { get; init; } = true;

    public bool ShowSplits { get; init; } = true;

    /// <summary>Off unless asked for, because attempts do not count while it is on.</summary>
    public bool ShowDebug { get; init; }
}
