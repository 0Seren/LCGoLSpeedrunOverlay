// Usage: LCGoL.Recorder <game process id>
// Waits for the overlay to send pictures, until the game exits or standard input is closed.
using System.Diagnostics;
using LCGoL.Core.Recording;
using LCGoL.Recorder;

if (args.Length != 1 || !int.TryParse(args[0], out int gameId))
{
    Console.Error.WriteLine("Give the game's process id.");
    return 2;
}

var logPath = Path.Combine(Path.GetTempPath(), "LCGoLOverlay", "recorder.log");
Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
void Log(string message) => File.AppendAllText(logPath, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");

try
{
    using var game = Process.GetProcessById(gameId);
    Com.Check(MediaFoundation.MFStartup(0x00020070, 0), "MFStartup");
    WarmUp();
    using var channel = FrameChannel.Create(FrameChannel.NameFor(gameId));
    using var recorder = new Recorder(gameId, Log);

    var stop = Task.Run(() => Console.In.ReadToEnd());
    Log("Recorder ready.");
    Run(channel, recorder, game, stop);
    return 0;
}
catch (Exception e)
{
    Log($"Recorder stopped: {e}");
    return 1;
}

// Loading the encoder takes about a second the first time. Do that now, not as the first level starts,
// and before the channel exists so that nothing is sent meanwhile.
void WarmUp()
{
    var path = Path.Combine(Path.GetDirectoryName(logPath)!, $"warmup-{Environment.ProcessId}.mp4");
    try
    {
        using (new Mp4Writer(path, 1920, 1080))
        {
        }

        File.Delete(path);
    }
    catch (Exception e)
    {
        Log($"The encoder did not load: {e.Message}");
    }
}

unsafe void Run(FrameChannel channel, Recorder recorder, Process game, Task stop)
{
    while (!stop.IsCompleted && !game.HasExited)
    {
        bool idle = true;
        while (channel.TryPeek(out var message, out byte* payload))
        {
            idle = false;
            try
            {
                recorder.Handle(message, payload);
            }
            catch (Exception e)
            {
                Log($"Recording failed: {e.Message}");
                recorder.Dispose();
            }

            channel.Advance();
            recorder.ReadAudio();
        }

        recorder.ReadAudio();
        if (idle)
            Thread.Sleep(2);
    }
}
