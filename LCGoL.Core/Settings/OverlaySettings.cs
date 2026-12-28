namespace LCGoL.Core.Settings;

/// <summary>What a hotkey can change.</summary>
public enum HotkeyAction
{
    IlMode,
    LevelTime,
    Splits,
    Debug,
    Recording,
}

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

    /// <summary>
    /// For practising levels: no full run is started, by the overlay or by LiveSplit. A run already under way
    /// goes on, so a key pressed by mistake does not lose it.
    /// </summary>
    public bool IlMode { get; set; }

    // Written as Hotkey does. Empty for no key.
    public string IlModeKey { get; set; } = "F5";
    public string LevelTimeKey { get; set; } = "F6";
    public string SplitsKey { get; set; } = "F7";
    public string DebugKey { get; set; } = "F8";
    public string RecordingKey { get; set; } = "F9";

    public string KeyFor(HotkeyAction action) => action switch
    {
        HotkeyAction.IlMode => IlModeKey,
        HotkeyAction.LevelTime => LevelTimeKey,
        HotkeyAction.Splits => SplitsKey,
        HotkeyAction.Debug => DebugKey,
        HotkeyAction.Recording => RecordingKey,
        _ => "",
    };

    /// <summary>Gives an action a key, taking it from any other action that had it.</summary>
    public OverlaySettings WithKey(HotkeyAction action, string key)
    {
        string Key(HotkeyAction other) =>
            other == action ? key
            : string.Equals(KeyFor(other), key, StringComparison.OrdinalIgnoreCase) ? ""
            : KeyFor(other);

        return this with
        {
            IlModeKey = Key(HotkeyAction.IlMode),
            LevelTimeKey = Key(HotkeyAction.LevelTime),
            SplitsKey = Key(HotkeyAction.Splits),
            DebugKey = Key(HotkeyAction.Debug),
            RecordingKey = Key(HotkeyAction.Recording),
        };
    }

    /// <summary>What the recording key changes to: 1080p, then 720p, then off, then 1080p again.</summary>
    /// <param name="height">The height being recorded at now, which "Auto" leaves to the free space.</param>
    public OverlaySettings WithNextRecording(int height) =>
        !RecordVideos ? this with { RecordVideos = true, VideoResolution = "1080p" }
        : height >= 1080 ? this with { VideoResolution = "720p" }
        : this with { RecordVideos = false };
}
