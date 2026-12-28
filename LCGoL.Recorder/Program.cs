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
void Log(string message)
{
    try
    {
        File.AppendAllText(logPath, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
    }
    catch (IOException)
    {
        // Logging must never end a recording.
    }
}

try
{
    using var game = Process.GetProcessById(gameId);
    Com.Check(MediaFoundation.MFStartup(0x00020070, 0), "MFStartup");
    WarmUp();
    using var channel = FrameChannel.Create(FrameChannel.NameFor(gameId));
    using var recorder = new Recorder(gameId, Log);
    using var inbox = new Inbox(channel);

    var stop = Task.Run(() => Console.In.ReadToEnd());
    Log("Recorder ready.");
    Run(inbox, recorder, game, stop);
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
        // Real pictures: the graphics card's encoder is not started until it is given some.
        using (var writer = new Mp4Writer(path, 1920, 1080))
        {
            var black = new byte[1920 * 1080 * 4];
            for (int i = 0; i < 30; i++)
                writer.WriteFrame(black, i * RecordingClock.PerSecond / 60);

            writer.Finish();
        }

        File.Delete(path);
    }
    catch (Exception e)
    {
        Log($"The encoder did not load: {e.Message}");
    }
}

void Run(Inbox inbox, Recorder recorder, Process game, Task stop)
{
    while (!stop.IsCompleted && !game.HasExited)
    {
        // One video failing must not cost the ones after it.
        try
        {
            if (inbox.TryTake(out var item, TimeSpan.FromMilliseconds(5)))
            {
                recorder.Handle(item.Message, item.Payload.AsSpan(0, item.Message.PayloadLength));
                inbox.Recycle(item);
            }
            else
            {
                recorder.FillPause(RecordingClock.Now);
            }

            recorder.ReadAudio();
        }
        catch (Exception e)
        {
            Log($"Recording failed: {e.Message}");
            recorder.Recover();
        }
    }
}
