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

    /// <summary>What the recording key changes to: 1080p, then 720p, then off, then 1080p again.</summary>
    /// <param name="height">The height being recorded at now, which "Auto" leaves to the free space.</param>
    public OverlaySettings WithNextRecording(int height) =>
        !RecordVideos ? this with { RecordVideos = true, VideoResolution = "1080p" }
        : height >= 1080 ? this with { VideoResolution = "720p" }
        : this with { RecordVideos = false };
}
