using System.Runtime.InteropServices;
using System.Text;
using LCGoL.Core.Memory;

namespace LCGoL.Core.Game;

/// <summary>Turns game memory into <see cref="GameSnapshot"/>s.</summary>
public sealed class GameReader(IMemoryReader memory)
{
    private const int AreaCodeCapacity = 64;

    private string _areaCode = "";

    /// <summary>A value that cannot be read right now keeps what it was in <paramref name="previous"/>.</summary>
    public GameSnapshot Read(in GameSnapshot previous) => new()
    {
        AreaCode = ReadAreaCode(previous.AreaCode),
        Level = Read(GameAddresses.Level, previous.Level),
        IsOnEndScreen = Read(GameAddresses.IsOnEndScreen, previous.IsOnEndScreen ? (byte)1 : (byte)0) != 0,
        PlayerCount = Read(GameAddresses.PlayerCount, previous.PlayerCount),
        SinglePlayerLoading = Read(GameAddresses.SinglePlayerLoading, previous.SinglePlayerLoading),
        CoopLoading = Read(GameAddresses.CoopLoading, previous.CoopLoading),
        CoopDeathLoading = Read(GameAddresses.CoopDeathLoading, previous.CoopDeathLoading),
        HasControl = Read(GameAddresses.HasControl, previous.HasControl ? (byte)1 : (byte)0) != 0,
        MenuIndicator = Read(GameAddresses.MenuIndicator, previous.MenuIndicator),
        GameTime = TimeSpan.FromMilliseconds(Read(GameAddresses.GameTime, (int)previous.GameTime.TotalMilliseconds)),
        RefreshRate = Read(GameAddresses.RefreshRate, previous.RefreshRate),
        PresentationInterval = Read(GameAddresses.PresentationInterval, previous.PresentationInterval),
    };

    private T Read<T>(PointerPath path, T fallback) where T : unmanaged
    {
        T value = default;
        return path.TryResolve(memory, out nint address)
               && memory.TryRead(address, MemoryMarshal.AsBytes(new Span<T>(ref value)))
            ? value
            : fallback;
    }

    private string ReadAreaCode(string? fallback)
    {
        Span<byte> bytes = stackalloc byte[AreaCodeCapacity];
        if (!GameAddresses.AreaCode.TryResolve(memory, out nint address) || !memory.TryRead(address, bytes))
            return fallback ?? "";

        int length = bytes.IndexOf((byte)0);
        if (length >= 0)
            bytes = bytes[..length];

        // This runs every frame, so only allocate a string when the area changes.
        if (!Ascii.Equals(bytes, _areaCode))
            _areaCode = Encoding.ASCII.GetString(bytes);

        return _areaCode;
    }
}
