using LCGoL.Core.Game;
using LCGoL.Core.Timing;

namespace LiveSplit.LCGoL;

/// <summary>Follows the game as it starts, runs and closes, and reports what happens in it.</summary>
internal sealed class GameWatcher : IDisposable
{
    private static readonly TimeSpan SearchInterval = TimeSpan.FromSeconds(0.5);

    private readonly TimeProvider _clock = TimeProvider.System;
    private long? _lastSearch;
    private GameProcess? _process;
    private GameReader? _reader;
    private GameStateTracker _tracker = new();
    private RunRules _rules = new(TimeProvider.System);

    /// <summary>The process ID of the running game, or null.</summary>
    public int? GameId { get; private set; }

    /// <summary>The latest values read from the game.</summary>
    public GameSnapshot Game { get; private set; }

    /// <param name="startRuns">False in IL mode.</param>
    public RunSignals Update(bool startRuns)
    {
        if (_process is { HasExited: true })
            Detach();

        if (_reader is null && !TryAttach())
            return RunSignals.None;

        Game = _reader!.Read(Game);
        _tracker.Update(Game);
        _rules.StartsRuns = startRuns;
        return _rules.Update(_tracker.IsLoading, Game);
    }

    private bool TryAttach()
    {
        if (_lastSearch is { } last && _clock.GetElapsedTime(last) < SearchInterval)
            return false;

        _lastSearch = _clock.GetTimestamp();
        _process = GameProcess.TryOpen();
        if (_process is null)
            return false;

        GameId = _process.Id;

        // Nothing from an earlier game may look like a change in this one.
        Game = default;
        _reader = new GameReader(_process);
        _tracker = new GameStateTracker();
        _rules = new RunRules(_clock);
        Log.Write("Found the game.");
        return true;
    }

    private void Detach()
    {
        _process?.Dispose();
        _process = null;
        _reader = null;
        GameId = null;
        Game = default; // Or its display settings would still be checked.
        Log.Write("The game has closed.");
    }

    public void Dispose() => _process?.Dispose();
}
