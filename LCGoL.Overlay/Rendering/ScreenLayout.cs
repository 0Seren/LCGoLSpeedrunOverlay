using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Where each widget goes, as fractions of the screen so it holds at any resolution. The places used
/// during play are beside or below the HUD and show only scenery.
/// </summary>
internal static class ScreenLayout
{
    public static Rectangle Splits(int width, int height) =>
        new(0, (int)(height * 0.921), (int)(width * 0.421), height);

    // The boards are up on the Level Complete and loading screens, in the top corners. There is room above
    // them for the new best banner.
    public static Rectangle PreviousBoard(int width, int height) =>
        new((int)(width * 0.02), (int)(height * 0.065), (int)(width * 0.265), (int)(height * 0.26));

    public static Rectangle NextBoard(int width, int height) =>
        new((int)(width * 0.735), (int)(height * 0.065), (int)(width * 0.98), (int)(height * 0.26));

    /// <summary>Beside Lara's portrait. Co-op puts Totec's on the right, so this side stays free.</summary>
    public static Rectangle LevelTime(int width, int height) =>
        new(0, (int)(height * 0.872), (int)(width * 0.148), (int)(height * 0.921));

    public static Rectangle Debug(int width, int height) =>
        new((int)(width * 0.575), (int)(height * 0.916), width, height);

    public static Rectangle HotkeyHelp(int width, int height) =>
        new((int)(width * 0.83), (int)(height * 0.737), width, (int)(height * 0.81));

    /// <summary>
    /// Above the stone border along the bottom, so that it covers moving scenery: a splice is easier to
    /// spot there than over a picture that never changes.
    /// </summary>
    public static Point IndicatorCentre(int width, int height) =>
        new(width - (int)IndicatorLength(height), (int)(height * 0.84));

    /// <summary>The length of the spinning indicator.</summary>
    public static float IndicatorLength(int height) => height / 36f;
}
