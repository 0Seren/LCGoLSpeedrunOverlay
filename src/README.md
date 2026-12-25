# Stand-alone overlay

An in-game overlay for speedrunning Lara Croft and the Guardian of Light, in C# on .NET 11.

## Running

    pwsh src\build.ps1
    src\bin\LCGoL.Launcher.exe     # before or after starting the game

Press Enter in the launcher to stop the overlay. The log is `%TEMP%\LCGoLOverlay\overlay.log`.

## Layout

| Project | Contents | Rule |
|---|---|---|
| `LCGoL.Core` | Memory addresses, game state, time formatting | No Windows or Direct3D calls, so it can be unit tested |
| `LCGoL.Core.Tests` | Tests for the above | |
| `LCGoL.Overlay` | The DLL injected into the game | `Hooking` finds the calls, `Direct3D` wraps the API, `Rendering` draws |
| `LCGoL.Launcher` | Injects and stops the DLL | No game logic |

On each `EndScene`: `GameReader` takes a `GameSnapshot`, `GameStateTracker` updates the state, and
`OverlayRenderer` asks each `IWidget` to draw.

## Things to know

- The game calls `EndScene` twice per frame and never calls `IDirect3DDevice9.Present`.
- Anything held in video memory must be released before `Reset`, or alt-tabbing breaks the game.
  Keep such resources in `OverlayRenderer`.
- Only the render thread may release them, so stopping is a request that the next frame carries out.
- Speedrunning needs VSync at 60 FPS; drawing must stay cheap.
- A loaded DLL cannot be unloaded. Each launch injects a fresh copy and stops the previous one.
- To add something on screen, implement `IWidget` and add it in `OverlayRuntime`.
