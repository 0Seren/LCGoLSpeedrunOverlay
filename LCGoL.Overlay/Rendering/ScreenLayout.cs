using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Where each widget goes, as fractions of the screen so it holds at any resolution. The places used
/// here are beside or below the HUD and show only scenery during play.
/// </summary>
internal static class ScreenLayout
{
    public static Rectangle Splits(int width, int height) =>
        new(0, (int)(height * 0.921), (int)(width * 0.421), height);

    // The boards are up on the Level Complete screen and the loading screen after it. On the former they
    // go to the right of the challenge text, below the score challenges and their rewards.
    public static Rectangle PreviousBoard(int width, int height) =>
        new((int)(width * 0.42), (int)(height * 0.47), (int)(width * 0.695), (int)(height * 0.745));

    public static Rectangle NextBoard(int width, int height) =>
        new((int)(width * 0.705), (int)(height * 0.47), (int)(width * 0.98), (int)(height * 0.745));

    /// <summary>Beside Lara's portrait. Co-op puts Totec's on the right, so this side stays free.</summary>
    public static Rectangle LevelTime(int width, int height) =>
        new(0, (int)(height * 0.872), (int)(width * 0.148), (int)(height * 0.921));

    public static Rectangle Debug(int width, int height) =>
        new((int)(width * 0.575), (int)(height * 0.916), width - (int)IndicatorSpace(height), height);

    public static Rectangle HotkeyHelp(int width, int height) =>
        new((int)(width * 0.83), (int)(height * 0.835), width, (int)(height * 0.908));

    public static Point IndicatorCentre(int width, int height) =>
        new(width - IndicatorSpace(height) / 2, height - IndicatorSpace(height) / 2);

    /// <summary>The length of the spinning indicator.</summary>
    public static float IndicatorLength(int height) => height / 36f;

    private static float IndicatorSpace(int height) => IndicatorLength(height) * 2;
}
