namespace LCGoL.Core.Memory;

/// <summary>Read access to the game's memory.</summary>
/// <remarks>Uses a pointer because .NET Framework, which the LiveSplit component runs on, has no spans.</remarks>
public unsafe interface IMemoryReader
{
    /// <summary>The address lcgol.exe is loaded at.</summary>
    nint ModuleBase { get; }

    /// <summary>Copies from the address into the buffer. Returns false, and never throws, if it cannot be read.</summary>
    bool TryRead(nint address, byte* buffer, int length);
}
