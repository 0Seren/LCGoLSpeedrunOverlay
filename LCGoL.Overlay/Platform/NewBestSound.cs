using System.Runtime.InteropServices;
using LCGoL.Overlay.Diagnostics;

namespace LCGoL.Overlay.Platform;

/// <summary>
/// The sound for a new personal best: the one https://github.com/fatalis/LiveSplit.LaraCroftGoL plays.
/// A newbest.wav in the data folder replaces it.
/// </summary>
internal sealed unsafe partial class NewBestSound(string dataDirectory)
{
    private const uint Async = 0x0001, NoDefault = 0x0002, Memory = 0x0004, FileName = 0x00020000;

    private static nint _builtIn;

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
            : PlayMemory(BuiltIn(), 0, Async | NoDefault | Memory);

        if (!played)
            Log.Write("The new best sound could not be played.");
    }

    /// <summary>Copied once and never freed: Windows reads it while the sound plays.</summary>
    private static nint BuiltIn()
    {
        if (_builtIn != 0)
            return _builtIn;

        using var resource = typeof(NewBestSound).Assembly.GetManifestResourceStream("NewBest.wav")
                             ?? throw new InvalidOperationException("The new best sound is not in the DLL.");
        int length = (int)resource.Length;
        var copy = (byte*)NativeMemory.Alloc((nuint)length);
        resource.ReadExactly(new Span<byte>(copy, length));
        return _builtIn = (nint)copy;
    }
}
