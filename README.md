# LCGoL Speedrun Overlay

An in-game overlay for speedrunning Lara Croft and the Guardian of Light. It shows load removed
times for individual levels (IL) and full game runs with splits, and keeps your best times.

## Using it

Download the latest zip from the releases page, extract it, and run `LCGoL.Launcher.exe` before or
after starting the game. Press Enter in the launcher to stop the overlay.

| Key | Shows or hides |
|---|---|
| F6 | Level (IL) time and best, left of Lara's portrait |
| F7 | Full run splits, along the bottom left |
| F8 | Debug panel, bottom right. Attempts do not count while it is shown |

The main menu lists these keys and what is on.

The spinning rectangle is green when the settings are legal for a run (VSync on at 60 Hz, debug panel
hidden) and red when they are not.

Times are saved in `%LOCALAPPDATA%\LCGoLOverlay`: levels in `runs.jsonl` and full runs in
`fullruns.jsonl`, one JSON object per line, under the SteamID of whoever is signed in. Put a
`newbest.wav` there to replace the new best sound. The log is `%TEMP%\LCGoLOverlay\overlay.log`.

To remove the overlay, delete the folder you extracted and the two folders above. Old copies of the
DLL in `%TEMP%\LCGoLOverlay` are cleared out by the launcher.

## Building

Needs the .NET 11 SDK and the "Desktop development with C++" workload in Visual Studio.

    build.cmd                  # or double-click it; close the game first so the smoke test runs
    bin\LCGoL.Launcher.exe

## Layout

| Project | Contents | Rule |
|---|---|---|
| `LCGoL.Core` | Memory addresses, game state, timing, run history and leaderboard rules | No Windows or Direct3D calls, so it can be unit tested |
| `LCGoL.Core.Tests` | Tests for the above | |
| `LCGoL.Overlay` | The DLL injected into the game | `Hooking` finds the calls, `Direct3D` wraps the API, `Rendering` draws |
| `LCGoL.Overlay.SmokeTest` | Runs the DLL against a real Direct3D 9 device | |
| `LCGoL.Launcher` | Injects and stops the DLL | No game logic |

On each `EndScene`: `GameReader` takes a `GameSnapshot`, `GameStateTracker` updates the state, and
`OverlayRenderer` asks each `IWidget` to draw.

## Leaderboards

Entries come from an `ILeaderboardSource`; `RunHistory` is the only one so far. A source must return
at once and do its loading in the background. Comparison rules live in `Leaderboard`, which does not
care where entries came from. Submitting runs anywhere would be separate from reading them.

An online source should probably have the launcher download to a file that the overlay reads, to keep
networking out of the game process.

Full game runs: `RunRules` turns the game state into `RunSignals` (start, split, reset, load), and
`FullRunTimer` acts on them. Another consumer, such as a LiveSplit connection, would take the same
signals.

## Things to know

- The game never calls `IDirect3DDevice9.Present`, so drawing happens at `EndScene`. It has been seen
  calling that twice per frame; nothing may rely on the number, which other graphics settings could
  change.
- Anything held in video memory must be released before `Reset`, or alt-tabbing breaks the game.
  Keep such resources in `OverlayRenderer`.
- Only the render thread may release them, so stopping is a request that the next frame carries out.
- Speedrunning needs VSync at 60 FPS; drawing must stay cheap.
- A loaded DLL cannot be unloaded. Each launch injects a fresh copy and stops the previous one.
- To add something on screen, implement `IWidget` and add it in `OverlayRuntime`.
