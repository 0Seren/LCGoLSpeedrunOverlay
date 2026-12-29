using System.Diagnostics;

namespace LCGoL.Overlay.SmokeTest;

/// <summary>
/// Tests what the overlay does about a game that hangs, which is to say why in its log and close it. That ends the program,
/// so each way of hanging has a program of its own, with its own temp folder, that this one looks after.
/// </summary>
internal static class Hangs
{
    public const string Option = "--hang";

    private const string Busy = "busy";

    public static int Run(string dll)
    {
        var root = Directory.CreateTempSubdirectory("lcgol-hangs").FullName;
        string[] ways = ["reset", "frame", "loader-lock", Busy];
        var passed = new bool[ways.Length];
        Parallel.For(0, ways.Length, i => passed[i] = Try(ways[i], dll, Path.Combine(root, ways[i])));
        Directory.Delete(root, recursive: true);
        return Array.TrueForAll(passed, ok => ok) ? 0 : 1;
    }

    private static bool Try(string way, string dll, string temp)
    {
        Directory.CreateDirectory(temp);
        var start = new ProcessStartInfo(Environment.ProcessPath!, [dll, Option, way])
        {
            UseShellExecute = false,
            Environment = { ["TMP"] = temp, ["TEMP"] = temp },
        };
        using var program = Process.Start(start)!;
        var running = Stopwatch.StartNew();
        bool ended = program.WaitForExit(TimeSpan.FromSeconds(80));
        double seconds = running.Elapsed.TotalSeconds;
        if (!ended)
        {
            program.Kill();
            program.WaitForExit();
        }

        var logFile = Path.Combine(temp, "LCGoLOverlay", "overlay.log");
        var log = File.Exists(logFile) ? File.ReadAllText(logFile) : "";
        bool closed = log.Contains("Closing the game");
        bool ok = way == Busy
            ? ended && program.ExitCode == 0 && !closed
            : ended && closed && log.Contains("stuck for 30 s") && seconds is > 29 and < 45;
        Console.WriteLine($"{(ok ? "pass" : "FAIL")}  hang, {way}: {(closed ? "closed" : ended ? "not closed" : "still there")} after {seconds:0} s");
        return ok;
    }

    /// <summary>Hangs, in the program started for it. Only the busy one comes back.</summary>
    public static int Hang(string way, string dll, TestDevice device, OverlayLibrary overlay)
    {
        FakeDriver.Install(device);
        overlay.Start();
        device.RunFrames(TimeSpan.FromMilliseconds(500));

        if (way == Busy)
            FakeDriver.BeforePresent = () => Work(dll, device);

        FakeDriver.PresentIsStuck = way == "frame";
        device.RunFrames(TimeSpan.FromMilliseconds(500));

        FakeDriver.ResetIsStuck = way is "reset" or "loader-lock";
        FakeDriver.HoldsLoaderLock = way == "loader-lock";
        return device.Reset() ? 0 : 1;
    }

    // Like a very long load: no frame is shown, but files are read and things made in video memory.
    private static void Work(string file, TestDevice device)
    {
        var working = Stopwatch.StartNew();
        var buffer = new byte[1 << 20];
        while (working.Elapsed < TimeSpan.FromSeconds(45))
        {
            using (var reading = File.OpenRead(file))
                reading.ReadExactly(buffer);
            for (int i = 0; i < 200; i++)
                TestDevice.Release(device.CreateRenderTarget());
        }
    }
}
