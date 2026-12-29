// Checks that the hooks install, draw, survive device resets and other programs, stop and start again.
// Usage: LCGoL.Overlay.SmokeTest <path to LCGoL.Overlay.dll> [options]
//        --recorder <LCGoL.Recorder.exe>  also records a video
//        --screenshot <file.png>          saves what the overlay draws
//        --only <case>                    one case by itself: rounds, removed, wrapped-early, wrapped, unloaded, tabbed-out
//        --hangs                          instead of the above, hangs in several ways, each in a program of its own. The
//                                         overlay must close those after half a minute, and leave alone one that is busy.
using System.Diagnostics;
using LCGoL.Overlay.SmokeTest;

if (args.Length == 0)
{
    Console.Error.WriteLine("Give the path to the published LCGoL.Overlay.dll.");
    return 2;
}

string? Option(string name) => Array.IndexOf(args, name) is >= 0 and var at && at + 1 < args.Length ? args[at + 1] : null;

var dll = Path.GetFullPath(args[0]);
if (args.Contains("--hangs"))
    return Hangs.Run(dll);

// Our own data folder, with every panel shown, whatever the user has chosen.
var data = Directory.CreateTempSubdirectory("lcgol-smoke").FullName;
File.WriteAllText(Path.Combine(data, "settings.json"), """{"ShowLevelTime":true,"ShowSplits":true,"ShowDebug":true}""");
Environment.SetEnvironmentVariable("LCGOL_OVERLAY_DATA", data);

using var device = new TestDevice(1920, 1080);
OtherOverlay.Install(device); // Before the overlay, as Steam is.
using var overlay = new OverlayLibrary(dll);

if (Option(Hangs.Option) is { } way)
    return Hangs.Hang(way, dll, device, overlay);

// A pixel on the top edge of the status panel.
const int x = 1200, y = 989;
bool passed = true, found = false;

void Check(string what, bool ok)
{
    Console.WriteLine($"{(ok ? "pass" : "FAIL")}  {what}");
    passed &= ok;
}

// The debug panel's edge, the level time panel, and the middle of the spinning indicator, which stays put
// while it turns.
bool Lit(int pixelX, int pixelY) => (device.Pixel(pixelX, pixelY) & 0x00FFFFFF) != 0;
bool Drawn() => Lit(x, y) && Lit(270, 970) && Lit(1890, 907);
void Frames(int milliseconds) => device.RunFrames(TimeSpan.FromMilliseconds(milliseconds));

void Case(string name, Action test)
{
    if (Option("--only") is { } only && only != name)
        return;

    found = true;
    test();
    overlay.Stop();
    Frames(200);
}

// A reset must succeed, and the other overlay must hear of it, or it would keep its video memory.
void CheckReset(string when)
{
    int seen = OtherOverlay.ResetsSeen;
    Check($"{when}: device resets", device.Reset());
    Check($"{when}: the other overlay was told", OtherOverlay.ResetsSeen == seen + 1);
}

Case("rounds", () =>
{
    for (int round = 1; round <= 2; round++)
    {
        Check($"round {round}: starts", overlay.Start());
        Frames(2000);
        Check($"round {round}: draws", Drawn());
        if (Option("--screenshot") is { } picture)
            device.SaveBackBuffer(Path.GetFullPath(picture));

        CheckReset($"round {round}");
        Frames(200);
        Check($"round {round}: draws after reset", Drawn());

        overlay.Stop();
        Frames(200);
        Check($"round {round}: stops drawing", !Drawn());
    }
});

Case("removed", () =>
{
    // Once, so that Windows' stand-in has gone, if there was one: it is the hook on Direct3D's own that goes.
    overlay.Start();
    Frames(300);
    overlay.Stop();
    Frames(200);

    var reset = OtherOverlay.Remember(device);
    overlay.Start();
    Frames(300);
    OtherOverlay.PutBack(reset);
    Frames(200);
    CheckReset("hook removed");
});

// These replace Reset in the device's table, which Direct3D makes anew when our text is drawn.
Case("wrapped-early", () =>
{
    overlay.Start();
    OtherOverlay.Wrap(device); // Before the first frame, so before Windows' stand-in has gone, if there is one.
    Frames(300);
    CheckReset("wrapped before the first frame");
});

Case("wrapped", () =>
{
    overlay.Start();
    Frames(400);
    OtherOverlay.Wrap(device);
    Frames(0);
    for (int i = 1; i <= 3; i++)
        CheckReset($"wrapped during play, {i}");
});

Case("unloaded", () =>
{
    overlay.Start();
    Frames(300);
    OtherOverlay.Wrap(device);
    Frames(0);
    CheckReset("wrapper there");
    OtherOverlay.Unload(device);
    Frames(300);
    CheckReset("wrapper unloaded");
});

// Tabbing out, as far as it can be done without a full screen game: showing a frame fails until the next reset.
Case("tabbed-out", () =>
{
    FakeDriver.Install(device);
    Check("tabbed out: starts", overlay.Start());
    Frames(500);
    Check("tabbed out: draws before", Drawn());
    FakeDriver.ScreenIsLost = true;
    Frames(500);
    Check("tabbed out: does not draw", !Drawn());
    FakeDriver.ScreenIsLost = false;
    Check("tabbed out: device resets", device.Reset());
    Frames(200);
    Check("tabbed out: draws again", Drawn());

    // A game that cannot reset its device makes a new one, and then frames are shown again without a reset.
    FakeDriver.ScreenIsLost = true;
    Frames(200);
    FakeDriver.ScreenIsLost = false;
    Frames(200);
    Check("tabbed out: draws again without a reset", Drawn());
});

if (!found)
    Check($"there is a case called {Option("--only")}", false);

// Recording, through the real hooks and recorder.
if (Option("--recorder") is { } recorderPath)
{
    var video = Path.Combine(data, "test.mp4");
    Environment.SetEnvironmentVariable("LCGOL_RECORD_TEST", video);

    var start = new ProcessStartInfo(Path.GetFullPath(recorderPath), [Environment.ProcessId.ToString()])
    {
        UseShellExecute = false,
        RedirectStandardInput = true,
    };
    using var recorder = Process.Start(start)!;
    Thread.Sleep(3000); // Let it load the encoder and create the channel.

    Check("recording: starts", overlay.Start());
    Frames(3000);
    Check("recording: device resets", device.Reset());
    Frames(1000);
    overlay.Stop();
    Frames(2000);

    recorder.StandardInput.Close();
    recorder.WaitForExit(TimeSpan.FromSeconds(10));
    long size = File.Exists(video) ? new FileInfo(video).Length : 0;
    Check($"recording: wrote a video ({size / 1000} KB)", size > 10_000);
}

Directory.Delete(data, recursive: true);
return passed ? 0 : 1;
