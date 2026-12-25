using LCGoL.Overlay.Direct3D;

namespace LCGoL.Overlay.Rendering;

/// <summary>Areas of the screen, as fractions so they hold at any resolution.</summary>
internal static class ScreenLayout
{
    // The strips below the HUD show only scenery during play.
    public static Rectangle BottomLeft(int width, int height) =>
        new(0, (int)(height * 0.921), (int)(width * 0.421), height);

    public static Rectangle BottomRight(int width, int height) =>
        new((int)(width * 0.575), (int)(height * 0.916), width, height);
}
