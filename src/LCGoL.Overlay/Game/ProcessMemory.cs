using LCGoL.Core.Memory;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Game;

/// <summary>The overlay runs inside the game, so the game's memory is our own.</summary>
internal sealed class ProcessMemory : IMemoryReader
{
    public nint ModuleBase { get; } = Native.GetModuleHandleW(0);

    public bool TryRead(nint address, Span<byte> buffer) => Native.TryRead(address, buffer);
}
