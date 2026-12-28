using LCGoL.Core.Game;

namespace LCGoL.Core.Timing;

/// <summary>Things that happen in a full game run. Anything that times a run acts on these.</summary>
[Flags]
public enum RunSignals
{
    None = 0,
    Reset = 1,
    Start = 2,
    Split = 4,
    LoadStarted = 8,
    LoadFinished = 16,
}

/// <summary>
/// When a full game run starts, splits, pauses and resets. These are the rules of
/// https://github.com/fatalis/LiveSplit.LaraCroftGoL, which runners already use.
/// </summary>
public sealed class RunRules(TimeProvider clock)
{
    public const string FirstAreaCode = "alc_1_it_beginning";

    // The end screen flag has been seen to flicker.
    private static readonly TimeSpan SplitCooldown = TimeSpan.FromSeconds(10);

    private GameSnapshot? _previous;
    private bool _wasLoading;
    private long? _lastSplit;

    /// <summary>False in IL mode. Everything else goes on, so a run already under way can be finished.</summary>
    public bool StartsRuns { get; set; } = true;

    /// <summary>Whether a new game is loading, or waiting for its timer to start.</summary>
    public static bool IsAtFirstLevelStart(in GameSnapshot game) =>
        game.AreaCode == FirstAreaCode && game.GameTime == TimeSpan.Zero;

    /// <param name="loading">From <see cref="GameStateTracker.IsLoading"/>.</param>
    public RunSignals Update(bool loading, in GameSnapshot game)
    {
        var signals = RunSignals.None;

        // Nothing has changed until there is something to compare with.
        if (_previous is { } previous)
        {
            bool inFirstArea = game.AreaCode == FirstAreaCode;
            if (inFirstArea && game.GameTime == TimeSpan.Zero && previous.GameTime > TimeSpan.Zero)
                signals |= RunSignals.Reset;

            if (StartsRuns && inFirstArea && game.GameTime > TimeSpan.Zero && previous.GameTime == TimeSpan.Zero)
                signals |= RunSignals.Start;

            if (game.IsOnEndScreen && !previous.IsOnEndScreen
                && (_lastSplit is not { } last || clock.GetElapsedTime(last) >= SplitCooldown))
            {
                signals |= RunSignals.Split;
                _lastSplit = clock.GetTimestamp();
            }
        }

        if (loading != _wasLoading)
            signals |= loading ? RunSignals.LoadStarted : RunSignals.LoadFinished;

        if (signals.HasFlag(RunSignals.Start))
            _lastSplit = null;

        _previous = game;
        _wasLoading = loading;
        return signals;
    }
}
