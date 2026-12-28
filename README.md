# LCGoL Speedrun Overlay

An in-game overlay for speedrunning Lara Croft and the Guardian of Light. It shows load removed
times for individual levels (IL) and full game runs with splits, and keeps your best times.

## Using it

Download the latest zip from the releases page, extract it, and run `LCGoL.Launcher.exe` before or
after starting the game. Press Enter in the launcher to stop the overlay.

| Key | Shows, hides or changes |
|---|---|
| F5 | IL mode: full runs do not start, for practising Temple of Light. A run already under way goes on |
| F6 | Level (IL) time and best, left of Lara's portrait |
| F7 | Full run splits, along the bottom left |
| F8 | Debug panel, bottom right. Attempts do not count while it is shown |
| F9 | Recording: 1080p, 720p, off. Takes effect from the next level started |

The main menu lists these keys and what is on. They can be changed in the settings.

The spinning rectangle is green when the settings are legal for a run (VSync on at 60 Hz, debug panel
hidden) and red when they are not.

## Videos

Each level you finish is recorded with the game's sound, in full runs too. Restarts and quits are thrown
away. The last 3 videos of each level are in `Videos\LCGoL\ILs\<level>\Recent` and the fastest 3 valid
ones in `PBs` (one video in both takes its space once). Rename a video to keep it for good.

The videos are limited to 30 GB or a quarter of your free space, whichever is less. Nothing is recorded
with under 10 GB free. The longest video is 10 minutes with under 50 GB free, 20 up to 500 GB, and 30
above that. The main menu says whether levels are being recorded. Tabbing out of the game does not end a
video; its last picture is held until you are back.

## Settings

LiveSplit users have a settings page (see below). Otherwise edit `%LOCALAPPDATA%\LCGoLOverlay\settings.json`; a
running overlay takes up changes at once:

| Setting | Values |
|---|---|
| `RecordVideos` | `true` or `false` |
| `VideoResolution` | `"Auto"` (720p with under 50 GB free), `"1080p"`, `"720p"` |
| `VideoFolder` | A folder such as `"D:\\LCGoL"`; `null` for Videos |
| `IlMode`, `ShowLevelTime`, `ShowSplits`, `ShowDebug` | `true` or `false` |
| `IlModeKey`, `LevelTimeKey`, `SplitsKey`, `DebugKey`, `RecordingKey` | A key such as `"F6"`, `"NumPad5"` or `"Ctrl+Shift+K"`; `""` for none |
| `LeaderboardUrl` | The address of a Google Sheet to use instead of the community's; `null` for that one |

Times are saved in `%LOCALAPPDATA%\LCGoLOverlay`: levels in `runs.jsonl` and full runs in
`fullruns.jsonl`, one JSON object per line, under the SteamID of whoever is signed in. Put a
`newbest.wav` there to replace the new best sound. The log is `%TEMP%\LCGoLOverlay\overlay.log`, with the video
recorder's in `recorder.log` beside it.

To remove the overlay, delete the folder you extracted and the two folders above (videos are separate). Old copies of the
DLL in `%TEMP%\LCGoLOverlay` are cleared out by the launcher.

## Building

Needs the .NET 11 SDK and the "Desktop development with C++" workload in Visual Studio.

    build.cmd                  # or double-click it; close the game first so the smoke test runs
    bin\LCGoL.Launcher.exe

## Layout

| Project | Contents | Rule |
|---|---|---|
| `LCGoL.Core` | Memory addresses, game state, timing, run history and leaderboard rules | No game or Direct3D calls, so it can be unit tested |
| `LCGoL.Core.Tests` | Tests for the above | |
| `LCGoL.Overlay` | The DLL injected into the game | `Hooking` finds the calls, `Direct3D` wraps the API, `Rendering` draws |
| `LCGoL.Overlay.SmokeTest` | Runs the DLL against a real Direct3D 9 device | |
| `LCGoL.Launcher` | Injects and stops the DLL | No game logic |
| `LCGoL.Recorder` | Encodes the videos in its own 64-bit process | The game only hands it frames |
| `LiveSplit.LCGoL` | The LiveSplit autosplitter, the only part on .NET Framework (4.8) | Compiles in the shared rules it needs, so it stays one file |

On each `EndScene`: `GameReader` takes a `GameSnapshot`, `GameStateTracker` updates the state, and
`OverlayRenderer` asks each `IWidget` to draw.

## Leaderboards

Entries come from an `ILeaderboardSource`. `RunHistory` holds the times on this PC and `SheetLeaderboard`
the published ones; `RunRecorder.Standings` puts the two together. A source must return at once and do
its loading in the background. Comparison rules live in `Leaderboard`, which does not care where entries
came from.

`LeaderboardDownload` fetches the community's public Google Sheet as CSV, on a background thread of the
game's process, and the last good copy is kept for when it cannot be reached. The sheet is only read:
admins add runs to it by hand. Another source, such as speedrun.com, would be another `ILeaderboardSource`.

Full game runs: `RunRules` turns the game state into `RunSignals` (start, split, reset, load), and
`FullRunTimer` acts on them. The LiveSplit autosplitter acts on the same signals, but there LiveSplit
owns the timer.

## LiveSplit autosplitter

Being tested, and not in LiveSplit's own list yet. `LiveSplit.LCGoL.dll` starts, splits, pauses for loads and resets by the
rules of [Fatalis's autosplitter](https://github.com/fatalis/LiveSplit.LaraCroftGoL). To try it:

1. Download `LiveSplit.LCGoL.dll` from the releases page, or build it (`bin\LiveSplit.LCGoL.dll`). Close LiveSplit
   and put it in LiveSplit's `Components` folder.
2. In LiveSplit's splits editor, deactivate the autosplitter it offers, or runs are split twice.
3. In the layout editor, add **Control > Lara Croft and the Guardian of Light**, and compare against Game Time.
4. For the overlay, double-click the component and tick **Show the overlay in the game**. It is off by default.

The same page has IL mode, the overlay's settings and the keys. **Level times and videos**, there or in LiveSplit's
right-click menu, lists the level times the overlay has saved with their videos, says which bests are not on the
leaderboard yet, and copies a time as a row of the sheet.

The DLL carries the launcher, overlay and recorder, unpacks them to `%LOCALAPPDATA%\LCGoLOverlay\app` and runs
the launcher without a window (`OverlayLauncher`). `RunPublisher` shares LiveSplit's run through `RunChannel`,
and the overlay shows it in place of its own timer for as long as LiveSplit is there. That also works with an
overlay started from `LCGoL.Launcher.exe`. Level times are always the overlay's own.

LiveSplit offers new versions when it starts. It does not offer betas, but does offer someone on a beta the
release that follows it. Nothing is offered to a DLL you built yourself.

Its log is `%TEMP%\LCGoLOverlay\livesplit.log`.

## Things to know

- The game never calls `IDirect3DDevice9.Present`, so drawing happens at `EndScene`. It has been seen
  calling that twice per frame; nothing may rely on the number, which other graphics settings could
  change.
- Anything held in video memory must be released before `Reset`, or alt-tabbing breaks the game.
  Keep such resources in `OverlayRenderer`, or for recording in `FrameCopier`.
- Only the render thread may release them, so stopping is a request that the next frame carries out.
- Speedrunning needs VSync at 60 FPS; drawing must stay cheap.
- A loaded DLL cannot be unloaded. Each launch injects a fresh copy and stops the previous one.
- To add something on screen, implement `IWidget` and add it in `OverlayRuntime`.
