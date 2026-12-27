namespace LCGoL.Core.Settings;

/// <summary>What the runner has chosen to see. Hidden things are still timed and saved.</summary>
public sealed record OverlaySettings
{
    public bool ShowLevelTime { get; init; } = true;

    public bool ShowSplits { get; init; } = true;

    /// <summary>Off unless asked for, because attempts do not count while it is on.</summary>
    public bool ShowDebug { get; init; }

    /// <summary>A Google Sheet to use in place of the built-in leaderboard.</summary>
    public string? LeaderboardUrl { get; init; }

    // These have set rather than init: the JSON source generator loses the default of an init property that
    // is missing from the file.

    /// <summary>Record a video of each level attempt that is finished.</summary>
    public bool RecordVideos { get; set; } = true;

    /// <summary>"Auto" (by free space), "1080p" or "720p".</summary>
    public string VideoResolution { get; set; } = "Auto";

    /// <summary>Where videos go, in place of an LCGoL folder in Videos.</summary>
    public string? VideoFolder { get; set; }
}
