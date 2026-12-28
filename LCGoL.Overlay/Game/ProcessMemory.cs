using LCGoL.Core.Memory;
using LCGoL.Overlay.Interop;

namespace LCGoL.Overlay.Game;

/// <summary>The overlay runs inside the game, so the game's memory is our own.</summary>
internal sealed unsafe class ProcessMemory : IMemoryReader
{
    public nint ModuleBase { get; } = Native.GetModuleHandleW(0);

    public bool TryRead(nint address, byte* buffer, int length) => Native.TryRead(address, new Span<byte>(buffer, length));
}
