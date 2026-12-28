using LCGoL.Core.Display;
using LCGoL.Overlay.Diagnostics;

namespace LCGoL.Overlay.Platform;

/// <summary>The run as LiveSplit times it, when LiveSplit is running with our autosplitter.</summary>
internal sealed class LiveSplitRun
{
    private readonly RunChannel? _channel;
    private bool _connected;

    public LiveSplitRun()
    {
        try
        {
            _channel = new RunChannel(RunChannel.NameFor(Environment.ProcessId));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Refused if LiveSplit runs as administrator and the game does not.
            Log.Write($"Cannot follow LiveSplit: {e.Message}");
        }
    }

    /// <summary>Null when LiveSplit is not there, and the overlay's own timer is to be shown.</summary>
    public RunView? Current()
    {
        var run = _channel?.Read();
        if (run is not null != _connected)
        {
            _connected = run is not null;
            Log.Write(_connected ? "Showing LiveSplit's run." : "LiveSplit has gone; showing our own timer.");
        }

        return run;
    }
}
