using LCGoL.Core.Memory;

namespace LCGoL.Core.Game;

/// <summary>
/// Every memory location we read, for the current PC build of the game. Most come from
/// https://github.com/fatalis/LiveSplit.LaraCroftGoL.
/// </summary>
public static class GameAddresses
{
    public static readonly PointerPath AreaCode = new(0xCA8E1C);
    public static readonly PointerPath Level = new(0x65C548);
    public static readonly PointerPath IsOnEndScreen = new(0x7C0DD0);
    public static readonly PointerPath PlayerCount = new(0xD7F8EC, 0x10);
    public static readonly PointerPath SinglePlayerLoading = new(0xA84CAC);
    public static readonly PointerPath CoopLoading = new(0xCEB5F8);
    public static readonly PointerPath CoopDeathLoading = new(0xCA8D0B);
    public static readonly PointerPath HasControl = new(0x64F3EE);
    public static readonly PointerPath MenuIndicator = new(0x77B1C8);
    public static readonly PointerPath GameTime = new(0xCA8EE4);

    // Fields of the D3DPRESENT_PARAMETERS the game keeps.
    public static readonly PointerPath RefreshRate = new(0x884554, 0x228);
    public static readonly PointerPath PresentationInterval = new(0x884554, 0x22C);
}
