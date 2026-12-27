using LCGoL.Core.Recording;
using LCGoL.Core.Settings;

namespace LCGoL.Overlay.Platform;

/// <summary>Where videos go and how to record them, from the settings and the room on the drive.</summary>
internal static class Recordings
{
    public static string Folder(OverlaySettings settings) => settings.VideoFolder is { Length: > 0 } chosen
        ? chosen
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "LCGoL");

    /// <returns>Null if there is too little room.</returns>
    public static RecordingPlan? Plan(OverlaySettings settings)
    {
        var folder = Folder(settings);
        long free;
        try
        {
            free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))!).AvailableFreeSpace;
        }
        catch (ArgumentException)
        {
            free = 100_000_000_000; // A network share does not say. Go on as if there were room.
        }

        return RecordingRules.Decide(free, new VideoLibrary(folder).TotalSize(), settings.VideoResolution);
    }
}
