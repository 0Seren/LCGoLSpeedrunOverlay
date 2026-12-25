using System.Buffers.Binary;
using System.Runtime.InteropServices;
using LCGoL.Overlay.Diagnostics;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// The sound for a new personal best. Plays newbest.wav from the data folder if there is one, and
/// otherwise a short chime made here, so no game audio has to be shipped.
/// </summary>
internal sealed unsafe partial class NewBestSound(string dataDirectory)
{
    private const uint Async = 0x0001, NoDefault = 0x0002, Memory = 0x0004, FileName = 0x00020000;

    private static nint _chime;

    [LibraryImport("winmm", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlayFile(string path, nint module, uint flags);

    [LibraryImport("winmm", EntryPoint = "PlaySoundW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlayMemory(nint wave, nint module, uint flags);

    public void Play()
    {
        var custom = Path.Combine(dataDirectory, "newbest.wav");
        bool played = File.Exists(custom)
            ? PlayFile(custom, 0, Async | NoDefault | FileName)
            : PlayMemory(Chime(), 0, Async | NoDefault | Memory);

        if (!played)
            Log.Write("The new best sound could not be played.");
    }

    /// <summary>Built once and never freed: Windows reads it while the sound plays.</summary>
    private static nint Chime()
    {
        if (_chime != 0)
            return _chime;

        const int rate = 22050, header = 44;
        ReadOnlySpan<double> notes = [783.99, 987.77, 1318.51]; // G5, B5, E6
        int perNote = rate / 9;
        int samples = perNote * notes.Length + rate / 4;
        var wave = new Span<byte>((void*)(_chime = (nint)NativeMemory.Alloc((nuint)(header + samples * 2))), header + samples * 2);

        "RIFF"u8.CopyTo(wave);
        BinaryPrimitives.WriteInt32LittleEndian(wave[4..], wave.Length - 8);
        "WAVEfmt "u8.CopyTo(wave[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(wave[16..], 16);       // format chunk size
        BinaryPrimitives.WriteInt16LittleEndian(wave[20..], 1);        // PCM
        BinaryPrimitives.WriteInt16LittleEndian(wave[22..], 1);        // mono
        BinaryPrimitives.WriteInt32LittleEndian(wave[24..], rate);
        BinaryPrimitives.WriteInt32LittleEndian(wave[28..], rate * 2); // bytes per second
        BinaryPrimitives.WriteInt16LittleEndian(wave[32..], 2);        // bytes per sample
        BinaryPrimitives.WriteInt16LittleEndian(wave[34..], 16);       // bits per sample
        "data"u8.CopyTo(wave[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(wave[40..], samples * 2);

        for (int i = 0; i < samples; i++)
        {
            int note = Math.Min(i / perNote, notes.Length - 1);
            double sinceNote = (i - note * perNote) / (double)rate;
            double value = Math.Sin(2 * Math.PI * notes[note] * sinceNote) * Math.Exp(-7 * sinceNote);
            BinaryPrimitives.WriteInt16LittleEndian(wave[(header + i * 2)..], (short)(value * 9000));
        }

        return _chime;
    }
}
