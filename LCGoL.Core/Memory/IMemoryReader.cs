namespace LCGoL.Core.Memory;

/// <summary>Read access to the game's memory.</summary>
public interface IMemoryReader
{
    /// <summary>The address lcgol.exe is loaded at.</summary>
    nint ModuleBase { get; }

    /// <summary>Fills the buffer from the address. Returns false, and never throws, if it cannot be read.</summary>
    bool TryRead(nint address, Span<byte> buffer);
}
