namespace LiveSplit.LCGoL;

/// <summary>The folder shared with the overlay, whose OverlayRuntime finds it in the same way.</summary>
internal static class DataFolder
{
    public static readonly string FullPath = Environment.GetEnvironmentVariable("LCGOL_OVERLAY_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LCGoLOverlay");
}
