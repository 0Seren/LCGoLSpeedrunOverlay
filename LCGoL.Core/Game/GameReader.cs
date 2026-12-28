using System.Text;
using LCGoL.Core.Memory;

namespace LCGoL.Core.Game;

/// <summary>Turns game memory into <see cref="GameSnapshot"/>s.</summary>
public sealed unsafe class GameReader(IMemoryReader memory)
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
        T value;
        return path.TryResolve(memory, out nint address)
               && memory.TryRead(address, (byte*)&value, sizeof(T))
            ? value
            : fallback;
    }

    private string ReadAreaCode(string? fallback)
    {
        byte* bytes = stackalloc byte[AreaCodeCapacity];
        if (!GameAddresses.AreaCode.TryResolve(memory, out nint address) || !memory.TryRead(address, bytes, AreaCodeCapacity))
            return fallback ?? "";

        int length = 0;
        while (length < AreaCodeCapacity && bytes[length] != 0)
            length++;

        // This runs every frame, so only allocate a string when the area changes.
        if (!IsAreaCode(bytes, length))
            _areaCode = Encoding.ASCII.GetString(bytes, length);

        return _areaCode;
    }

    private bool IsAreaCode(byte* bytes, int length)
    {
        if (length != _areaCode.Length)
            return false;

        for (int i = 0; i < length; i++)
        {
            if (bytes[i] != _areaCode[i])
                return false;
        }

        return true;
    }
}
