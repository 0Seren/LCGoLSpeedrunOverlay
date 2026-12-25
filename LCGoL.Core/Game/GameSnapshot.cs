namespace LCGoL.Core.Game;

/// <summary>The raw values read from the game at one moment.</summary>
public readonly record struct GameSnapshot
{
    public string? AreaCode { get; init; }
    public GameLevel Level { get; init; }
    public bool IsOnEndScreen { get; init; }
    public byte PlayerCount { get; init; }
    public byte SinglePlayerLoading { get; init; }
    public byte CoopLoading { get; init; }
    public byte CoopDeathLoading { get; init; }
    public bool HasControl { get; init; }
    public int MenuIndicator { get; init; }
    public TimeSpan GameTime { get; init; }
    public int RefreshRate { get; init; }
    public int PresentationInterval { get; init; }

    /// <summary>Speedruns require VSync on at 60Hz, because a higher frame rate moves the player faster.</summary>
    public bool HasValidDisplaySettings => PresentationInterval == 1 && RefreshRate is 59 or 60;
}
