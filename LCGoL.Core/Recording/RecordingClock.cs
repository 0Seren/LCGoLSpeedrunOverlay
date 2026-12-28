using System.Diagnostics;

namespace LCGoL.Core.Recording;

/// <summary>
/// The time both processes stamp things with: the performance counter in 100 nanosecond units, which is
/// also what Windows stamps captured audio with.
/// </summary>
public static class RecordingClock
{
    public const long PerSecond = 10_000_000;

    public static long Now => (long)((Int128)Stopwatch.GetTimestamp() * PerSecond / Stopwatch.Frequency);
}
