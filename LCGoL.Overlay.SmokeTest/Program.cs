// Usage: LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> [screenshot.png]
// Checks that the hooks install, draw, survive a device reset, stop and start again.
using LCGoL.Overlay.SmokeTest;

if (args.Length == 0)
{
    Console.Error.WriteLine("Give the path to the published LCGoL.Overlay.dll.");
    return 2;
}

// Our own data folder, with every panel shown, whatever the user has chosen.
var data = Directory.CreateTempSubdirectory("lcgol-smoke").FullName;
File.WriteAllText(Path.Combine(data, "settings.json"), """{"ShowLevelTime":true,"ShowSplits":true,"ShowDebug":true}""");
Environment.SetEnvironmentVariable("LCGOL_OVERLAY_DATA", data);

using var device = new TestDevice(1920, 1080);
using var overlay = new OverlayLibrary(Path.GetFullPath(args[0]));

// A pixel on the top edge of the status panel.
const int x = 1200, y = 989;
bool passed = true;

void Check(string what, bool ok)
{
    Console.WriteLine($"{(ok ? "pass" : "FAIL")}  {what}");
    passed &= ok;
}

// The debug panel's edge, the level time panel, and the middle of the spinning indicator, which stays put
// while it turns.
bool Lit(int pixelX, int pixelY) => (device.Pixel(pixelX, pixelY) & 0x00FFFFFF) != 0;
bool Drawn() => Lit(x, y) && Lit(270, 970) && Lit(1890, 1050);

for (int round = 1; round <= 2; round++)
{
    Check($"round {round}: starts", overlay.Start());
    device.RunFrames(TimeSpan.FromSeconds(2));
    Check($"round {round}: draws", Drawn());

    if (args.Length > 1)
        device.SaveBackBuffer(Path.GetFullPath(args[1]));

    Check($"round {round}: device resets", device.Reset());
    device.RunFrames(TimeSpan.FromMilliseconds(200));
    Check($"round {round}: draws after reset", Drawn());

    overlay.Stop();
    device.RunFrames(TimeSpan.FromMilliseconds(200));
    Check($"round {round}: stops drawing", !Drawn());
}

Directory.Delete(data, recursive: true);
return passed ? 0 : 1;
