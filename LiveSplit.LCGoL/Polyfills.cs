using System.Diagnostics;

// Newer .NET types that the shared code uses and .NET Framework lacks.

namespace System
{
    public abstract class TimeProvider
    {
        public static TimeProvider System { get; } = new StopwatchTimeProvider();

        public abstract long GetTimestamp();

        public abstract TimeSpan GetElapsedTime(long startingTimestamp);

        private sealed class StopwatchTimeProvider : TimeProvider
        {
            public override long GetTimestamp() => Stopwatch.GetTimestamp();

            public override TimeSpan GetElapsedTime(long startingTimestamp) =>
                TimeSpan.FromSeconds((GetTimestamp() - startingTimestamp) / (double)Stopwatch.Frequency);
        }
    }
}

namespace System.Runtime.CompilerServices
{
    /// <summary>The compiler needs this for <c>init</c> properties.</summary>
    internal static class IsExternalInit;
}
