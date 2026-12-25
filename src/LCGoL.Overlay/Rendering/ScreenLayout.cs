using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>
/// Where each widget goes, as fractions of the screen so it holds at any resolution. The strips used
/// here are below the HUD and show only scenery during play, in solo and co-op.
/// </summary>
internal static class ScreenLayout
{
    public static Rectangle Splits(int width, int height) =>
        new(0, (int)(height * 0.921), (int)(width * 0.421), height);

    public static Rectangle Debug(int width, int height) =>
        new((int)(width * 0.575), (int)(height * 0.916), width - (int)IndicatorSpace(height), height);

    public static Point IndicatorCentre(int width, int height) =>
        new(width - IndicatorSpace(height) / 2, height - IndicatorSpace(height) / 2);

    /// <summary>The length of the spinning indicator.</summary>
    public static float IndicatorLength(int height) => height / 36f;

    private static float IndicatorSpace(int height) => IndicatorLength(height) * 2;
}
