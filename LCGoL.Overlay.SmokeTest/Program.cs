// Usage: LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> [screenshot.png] [--recorder <LCGoL.Recorder.exe>]
//        LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> --stuck
//        LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> --stuck-frame
//        LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> --stuck-loader
//        LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> --busy
//        The last works for 45 seconds without showing a frame, and must be left alone.
//        The others hang in a reset, in showing a frame, and in a reset holding a lock of Windows. The overlay must end the program after half a minute, and say why in its log.
// Checks that the hooks install, draw, survive a device reset, stop and start again.
using System.Diagnostics;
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
OtherOverlay.Install(device); // Before the overlay, as Steam is.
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
bool Drawn() => Lit(x, y) && Lit(270, 970) && Lit(1890, 907);

for (int round = 1; round <= 2; round++)
{
    Check($"round {round}: starts", overlay.Start());
    device.RunFrames(TimeSpan.FromSeconds(2));
    Check($"round {round}: draws", Drawn());

    if (args.Length > 1 && !args[1].StartsWith('-'))
        device.SaveBackBuffer(Path.GetFullPath(args[1]));

    int seen = OtherOverlay.ResetsSeen;
    Check($"round {round}: device resets", device.Reset());
    Check($"round {round}: the other overlay was told", OtherOverlay.ResetsSeen == seen + 1);
    device.RunFrames(TimeSpan.FromMilliseconds(200));
    Check($"round {round}: draws after reset", Drawn());

    overlay.Stop();
    device.RunFrames(TimeSpan.FromMilliseconds(200));
    Check($"round {round}: stops drawing", !Drawn());
}

// Another program takes our Reset hook away.
var reset = OtherOverlay.Remember(device);
overlay.Start();
device.RunFrames(TimeSpan.FromMilliseconds(300));
OtherOverlay.PutBack(reset);
device.RunFrames(TimeSpan.FromMilliseconds(200));
Check("hook removed: device resets", device.Reset());
overlay.Stop();
device.RunFrames(TimeSpan.FromMilliseconds(200));

// Reset is replaced in the device's table, and then Direct3D's own is back: two changes in a program that is new to
// Windows, and one otherwise.
overlay.Start();
OtherOverlay.Wrap(device);
device.RunFrames(TimeSpan.FromMilliseconds(300));
Check("wrapped and unwrapped: device resets", device.Reset());
overlay.Stop();
device.RunFrames(TimeSpan.FromMilliseconds(200));

// Tabbing out, as far as it can be done without a full screen game: showing a frame fails until the next reset.
FakeDriver.Install(device);
Check("tabbed out: starts", overlay.Start());
device.RunFrames(TimeSpan.FromMilliseconds(500));
Check("tabbed out: draws before", Drawn());

if (args.Contains("--stuck-frame"))
{
    FakeDriver.PresentIsStuck = true;
    device.RunFrames(TimeSpan.FromSeconds(1));
    return 1; // Not reached.
}

if (args.Contains("--busy"))
{
    FakeDriver.BeforePresent = () =>
    {
        var working = Stopwatch.StartNew();
        var file = new byte[1 << 20];
        while (working.Elapsed < TimeSpan.FromSeconds(45))
        {
            using (var reading = File.OpenRead(Path.GetFullPath(args[0])))
                reading.ReadExactly(file);
            for (int i = 0; i < 200; i++)
                TestDevice.Release(device.CreateRenderTarget());
        }
    };
    device.RunFrames(TimeSpan.FromMilliseconds(500));
    Check("busy: left alone", true);
    overlay.Stop();
    return passed ? 0 : 1;
}

if (args.Contains("--stuck") || args.Contains("--stuck-loader"))
{
    FakeDriver.HoldsLoaderLock = args.Contains("--stuck-loader");
    FakeDriver.ResetIsStuck = true;
    device.Reset();
    return 1; // Not reached.
}

FakeDriver.ScreenIsLost = true;
device.RunFrames(TimeSpan.FromMilliseconds(500));
Check("tabbed out: does not draw", !Drawn());
FakeDriver.ScreenIsLost = false;
Check("tabbed out: device resets", device.Reset());
device.RunFrames(TimeSpan.FromMilliseconds(200));
Check("tabbed out: draws again", Drawn());

// A game that cannot reset its device makes a new one, and then frames are shown again without a reset.
FakeDriver.ScreenIsLost = true;
device.RunFrames(TimeSpan.FromMilliseconds(200));
FakeDriver.ScreenIsLost = false;
device.RunFrames(TimeSpan.FromMilliseconds(200));
Check("tabbed out: draws again without a reset", Drawn());
overlay.Stop();
device.RunFrames(TimeSpan.FromMilliseconds(200));

// Recording, through the real hooks and recorder.
int option = Array.IndexOf(args, "--recorder");
if (option >= 0 && option + 1 < args.Length)
{
    var video = Path.Combine(data, "test.mp4");
    Environment.SetEnvironmentVariable("LCGOL_RECORD_TEST", video);

    var start = new ProcessStartInfo(Path.GetFullPath(args[option + 1]), [Environment.ProcessId.ToString()])
    {
        UseShellExecute = false,
        RedirectStandardInput = true,
    };
    using var recorder = Process.Start(start)!;
    Thread.Sleep(3000); // Let it load the encoder and create the channel.

    Check("recording: starts", overlay.Start());
    device.RunFrames(TimeSpan.FromSeconds(3));
    Check("recording: device resets", device.Reset());
    device.RunFrames(TimeSpan.FromSeconds(1));
    overlay.Stop();
    device.RunFrames(TimeSpan.FromSeconds(2));

    recorder.StandardInput.Close();
    recorder.WaitForExit(TimeSpan.FromSeconds(10));
    long size = File.Exists(video) ? new FileInfo(video).Length : 0;
    Check($"recording: wrote a video ({size / 1000} KB)", size > 10_000);
}

Directory.Delete(data, recursive: true);
return passed ? 0 : 1;
