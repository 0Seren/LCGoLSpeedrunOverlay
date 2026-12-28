using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using LCGoL.Core.Timing;

namespace LCGoL.Core.Display;

/// <summary>
/// LiveSplit's run in shared memory, for the overlay to show. Either side may start first and neither waits
/// for the other: there is one block, which the writer overwrites and the reader copies.
/// </summary>
/// <remarks>The writer may be 64-bit .NET Framework and the reader is 32-bit, so the layout is fixed.</remarks>
#if NET
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
public sealed unsafe class RunChannel : IDisposable
{
    private const int Magic = 0x4C475231; // "LGR1"
    private const int NameCapacity = 32;
    private const long NoTime = long.MinValue;

    /// <summary>How long after its last update LiveSplit is taken to have gone.</summary>
    private static readonly long Patience = 3 * Stopwatch.Frequency;

    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private readonly Block* _block;
    private readonly string[] _names = ["", "", "", ""];

    public RunChannel(string name)
    {
        _file = MemoryMappedFile.CreateOrOpen(name, sizeof(Block));
        _view = _file.CreateViewAccessor(0, sizeof(Block));
        byte* start = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref start);
        _block = (Block*)start;
    }

    public static string NameFor(int gameProcessId) => $"LCGoLLiveSplit-{gameProcessId}";

    /// <summary>Call often: the reader takes silence to mean the writer has gone.</summary>
    public void Write(RunView run)
    {
        int sequence = BeginWrite();
        _block->Magic = Magic;
        _block->WrittenAt = Stopwatch.GetTimestamp();
        _block->Status = (int)run.Status;
        _block->Completed = run.Completed;
        _block->Time = run.Time.Ticks;
        _block->CurrentSplitTime = run.CurrentSplitTime.Ticks;
        _block->IsValid = run.IsValid ? 1 : 0;
        _block->IsTicking = run.IsTicking ? 1 : 0;
        _block->RowCount = Math.Min(run.Rows.Count, RunView.Columns);
        for (int i = 0; i < _block->RowCount; i++)
            WriteRow(Row(_block, i), run.Rows[i]);

        EndWrite(sequence);
    }

    /// <summary>Tells the reader at once that there is nothing more to come.</summary>
    public void WriteGone()
    {
        int sequence = BeginWrite();
        _block->Magic = 0;
        EndWrite(sequence);
    }

    /// <summary>The run as it is now, or null if LiveSplit is not there.</summary>
    public RunView? Read()
    {
        // The writer needs well under a microsecond, so a few attempts are plenty. If it died while
        // writing, no attempt succeeds.
        Block copy;
        for (int attempt = 0; attempt < 100; attempt++)
        {
            int before = Volatile.Read(ref _block->Sequence);
            if ((before & 1) == 0)
            {
                copy = *_block;
                Thread.MemoryBarrier();
                if (Volatile.Read(ref _block->Sequence) == before)
                    return ToView(&copy);
            }

            Thread.SpinWait(20);
        }

        return null;
    }

    private RunView? ToView(Block* block)
    {
        long age = Stopwatch.GetTimestamp() - block->WrittenAt;
        if (block->Magic != Magic || age > Patience)
            return null;

        // LiveSplit updates less often than the game draws, so carry the time on from its last update.
        var since = block->IsTicking != 0 && age > 0
            ? TimeSpan.FromSeconds(age / (double)Stopwatch.Frequency)
            : TimeSpan.Zero;

        int count = Math.Max(0, Math.Min(block->RowCount, RunView.Columns));
        var rows = new RunRow[count];
        for (int i = 0; i < count; i++)
        {
            var row = Row(block, i);
            rows[i] = new RunRow(ReadName(row, i), ToTime(row->Time), ToTime(row->Target));
        }

        return new RunView
        {
            Status = (FullRunStatus)block->Status,
            Rows = rows,
            Completed = block->Completed,
            Time = TimeSpan.FromTicks(block->Time) + since,
            CurrentSplitTime = TimeSpan.FromTicks(block->CurrentSplitTime) + since,
            IsValid = block->IsValid != 0,
            IsTicking = block->IsTicking != 0,
        };
    }

    // An odd sequence means a write is under way. Setting the lowest bit also recovers from a writer that
    // died part way through.
    private int BeginWrite()
    {
        int sequence = _block->Sequence | 1;
        _block->Sequence = sequence;
        Thread.MemoryBarrier();
        return sequence;
    }

    private void EndWrite(int sequence) => Volatile.Write(ref _block->Sequence, unchecked(sequence + 1));

    private static void WriteRow(RowBlock* block, RunRow row)
    {
        block->Time = row.Time?.Ticks ?? NoTime;
        block->Target = row.Target?.Ticks ?? NoTime;
        block->NameLength = Math.Min(row.Name.Length, NameCapacity);
        for (int i = 0; i < block->NameLength; i++)
            block->Name[i] = row.Name[i];
    }

    // Read on every frame, so only allocate a string when the name changes.
    private string ReadName(RowBlock* row, int index)
    {
        int length = Math.Max(0, Math.Min(row->NameLength, NameCapacity));
        var known = _names[index];
        bool same = known.Length == length;
        for (int i = 0; same && i < length; i++)
            same = known[i] == row->Name[i];

        return same ? known : _names[index] = new string(row->Name, 0, length);
    }

    private static TimeSpan? ToTime(long ticks) => ticks == NoTime ? null : TimeSpan.FromTicks(ticks);

    private static RowBlock* Row(Block* block, int index) => (RowBlock*)block->Rows + index;

    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _file.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct RowBlock
    {
        public const int Size = 8 + 8 + 4 + NameCapacity * 2;

        public long Time;
        public long Target;
        public int NameLength;
        public fixed char Name[NameCapacity];
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct Block
    {
        public int Magic;
        public int Sequence;
        public long WrittenAt;
        public long Time;
        public long CurrentSplitTime;
        public int Status;
        public int Completed;
        public int IsValid;
        public int IsTicking;
        public int RowCount;
        public fixed byte Rows[RunView.Columns * RowBlock.Size];
    }
}
