namespace LCGoL.Core.Recording;

/// <param name="Height">The most lines a video has.</param>
/// <param name="Longest">An attempt longer than this is not kept.</param>
/// <param name="FolderLimit">The most the videos together may take, in bytes.</param>
public sealed record RecordingPlan(int Height, TimeSpan Longest, long FolderLimit);

/// <summary>How to record, given the room there is.</summary>
public static class RecordingRules
{
    private const long Gigabyte = 1_000_000_000;

    /// <param name="free">Free on the videos' drive.</param>
    /// <param name="ours">What our videos there already take.</param>
    /// <param name="resolution">"1080p", "720p", or anything else to go by free space.</param>
    /// <returns>Null if there is too little room to record at all.</returns>
    public static RecordingPlan? Decide(long free, long ours, string? resolution)
    {
        if (free < 10 * Gigabyte)
            return null;

        int height = resolution switch
        {
            "1080p" => 1080,
            "720p" => 720,
            _ => free >= 50 * Gigabyte ? 1080 : 720,
        };
        int minutes = free < 50 * Gigabyte ? 10 : free <= 500 * Gigabyte ? 20 : 30;

        // A quarter of what would be free without our videos, so the limit does not shrink as they are made.
        return new(height, TimeSpan.FromMinutes(minutes), Math.Min(30 * Gigabyte, (free + ours) / 4));
    }
}
