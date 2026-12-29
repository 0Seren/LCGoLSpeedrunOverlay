# Project notes

## Decisions (with the project owner, December 2026)

- Stand-alone app with an in-game overlay, in C# only, plus a LiveSplit autosplitter (see LiveSplit).
- No EasyHook: it could get stuck until a PC restart.
- Maintainability matters. The old code's bitmap handling and memory watching are not a model to copy.
- Timing is load removed time, not the in-game timer, which is broken.
- An individual level (IL) is timed from the level finishing loading to the Level Complete screen.
  All Rewards ILs might need something else; nobody is known to run them.
- Loading is defined as in https://github.com/fatalis/LiveSplit.LaraCroftGoL (already ported).
- Leaderboard: our own (proof of concept first). Leave the old community Google Sheet alone and do not
  import its in-game-timer times. A world record needs video; times without video may be shown only as
  "unverified" reference. No automated submission for now.
- Speedrunning requires VSync at 60 FPS, because a higher frame rate moves the player faster.
- Screen space: the strips below the HUD (bottom left and right) are free during play. The Level
  Complete screen matters for time and rewards, so do not cover it.
- The game dislikes alt-tabbing, so the launcher must work when started before the game.

- Times are always saved locally, per Steam account (SteamID and display name, never the login name).
  Leaderboard sources are separate from leaderboard rules so an online one can be added.
- A new best plays a sound, as the LiveSplit autosplitter does, but only when beating an earlier time.
  The owner chose the same sound: `Resources/UI_reward_b_05_left.wav` from that repository (WTFPL),
  copied to `LCGoL.Overlay/Assets/NewBest.wav`. It appears to be the game's own audio.
- The spinning rectangle shows that the settings are legal and makes video splicing harder. It sits
  over gameplay at the right edge, above the stone border, for that reason. It is weak
  alone because it repeats every revolution half; a running clock beside it has been suggested.

- Full game runs: build our own splitter (to see splits in game, and for people without LiveSplit),
  keeping the run rules separate from what acts on them. The same `RunSignals` drive LiveSplit.
- Splits go bottom left and debug info bottom right (others may prefer otherwise; `ScreenLayout`).
  Totec's portrait mirrors Lara's on the right in co-op.
- The IL time and its PB are always visible left of Lara's portrait (`LevelTimePanel`); the run
  total ends the splits strip. The debug panel only shows raw game readings, so hiding it loses no
  timing.
- Panels are hidden with F6 (IL time), F7 (splits) and F8 (debug) unless other keys are chosen, remembered in `settings.json`.
  Hidden panels are still timed and saved. The spinning rectangle cannot be hidden.
- Attempts do not count while the debug panel is shown, so it is off by default.
- Splits are always shown while enabled, menus included. The main menu also lists the F keys.
- Any% is NG+ on a completed save and All Rewards starts from nothing. ILs are played like Any%, so
  level times from full runs go on the same IL board. All Rewards is not supported yet.
- The first level's IL starts with the game's timer, as a full run does. Other levels start when
  loading ends. A split also counts the time since the previous Level Complete screen.
- Horizontal splits during play.
- Leaderboards for the completed and the next level, side by side, are in the top corners from the
  Level Complete screen until the next load finishes, showing the run just done, the runner's best and
  position. The owner preferred the corners to keeping the Level Complete screen uncovered. Loading a
  level from its start (game time 0), from the menu say, shows that level's board too. The game has the
  new level number by the time the load starts, so a replay is told apart from moving on.
- Board colours: gold, silver and bronze places, the runner's own best blue, and a slower latest run
  red on its own row. Beating a best raises a flashing banner.
- The online leaderboard is a Google Sheet that everyone can read and only the owner and admins can
  edit. Runs are submitted to them by hand; the app never writes. speedrun.com or something else may
  replace it behind `ILeaderboardSource`. Columns are in `SheetCsv`. Format the whole sheet as plain
  text, or Sheets rewrites times and rounds SteamIDs.
- `leaderboard.csv` in the data folder is used instead of the sheet (`docs/sample-leaderboard.csv`).

## Lessons learned

### The game and Direct3D
- `lcgol.exe` is 32-bit, loads at 0x400000 and uses the system `d3d9.dll`. Steam's overlay is loaded too.
- It has been seen calling `EndScene` twice per frame (about 120/s; triple buffering setting not
  noted, and nothing relies on the number) and never `IDirect3DDevice9.Present`. Drawing in a
  Present hook shows nothing. This likely explains the old code's repeated game times per frame.
- `EndScene` in d3d9 starts `6A 14 B8 ..`, not the hot patch prologue `8B FF 55 8B EC`, so the hook
  relocates whole instructions.
- A NULLREF device is enough to find function addresses, but has no swap chain.
- Release video memory before `Reset`, on the render thread, or alt-tabbing breaks the game.
- The memory protection patch from the owner's C++ wrapper
  (https://github.com/0Seren/LCGoL-D3D9-Wrapper, `MemoryProtectionHack.cpp`) is **not needed** for these
  hooks: verified in game, including alt-tab and exit. A C# port is in commit e46c45f if ever needed.

### .NET
- Native AOT libraries cannot be unloaded. Each launch loads a fresh copy and stops the old one.
- Native AOT needs the MSVC x86/x64 linker (the "Desktop development with C++" workload), though no C++
  is written. Runners do not need it.

### Tooling problems seen
- The Visual Studio installer failed updating the VC++ Redistributable (error 1622, cannot open its log),
  leaving `link.exe` installed but the component unregistered. `build.ps1` works around it.
- A double-clicked console window closes on exit and hides errors, so the launcher waits for Enter.

### Bugs found in old code (not copied)
- `TimeSpanExtensions.ToTimerString` padded milliseconds on the right: 5 ms showed as `.500`.
- The C++ wrapper's `GameData.cpp` set `_validsettings = true` straight after the check that cleared it.
- The old `ResetHook` returned success even when `Reset` failed.

### LiveSplit
Decisions (December 2026):
- One DLL, `LiveSplit.LCGoL.dll`, in this repository. It will carry the launcher, overlay and recorder
  inside it, unpack them and run them. Everything but this DLL stays on the current .NET.
- LiveSplit owns the timer for full runs, and the overlay will show LiveSplit's time and splits, so
  there is one clock. Without LiveSplit the overlay times the run itself. ILs are always our own timer.
- The overlay is off by default for LiveSplit users: an update must not inject into anyone's game unasked.
- The overlay still times and saves full runs itself while showing LiveSplit's, so `fullruns.jsonl` may differ
  from LiveSplit by a few milliseconds (3 and 7 ms in the first real test).
- If the launcher ends while the game is open, the autosplitter starts it again, three times at most. One that finds
  another launcher open waits its turn, so stopping the stand-alone one lets LiveSplit's take over.
- The autosplitter closes the launcher's input to stop it, which also happens if LiveSplit crashes. Only one
  launcher runs at a time (a mutex), because two would run two recorders.
- People install it by hand until testing is done. Only then ask to replace Fatalis's entry in
  `LiveSplit.AutoSplitters.xml`, after asking them and the game's moderators.
- Steps: timing only; bundle and start the overlay; settings page; release and updates; the listing.

- IL mode only stops new runs from starting, so pressing its key by mistake in a run costs nothing. It is one
  setting for the overlay and LiveSplit. The strip says when it is on.
- The settings are in `settings.json` for both; each looks for changes every half second (`SettingsStore`,
  `SharedSettings`). Only "Show the overlay" is LiveSplit's, kept with the layout or splits.
- Fatalis's autosplitter has no settings. It plays a sound and logs new bests of the in-game timer. Ours has
  the level times window instead, from our own times, so without the overlay there is neither.
- `VideoFiles.Find` matches a video to a run by level, time and date. A renamed video is not found.

- After a crash the game comes back without a `Reset` signal, so `Start` must end the old run itself.
- Either side can find `settings.json` in use by the other: reading and saving are both tried again.
- Not known: whether a co-op load can start while the end screen flag is still up. It is handled as Fatalis does,
  which pauses at once; look at it in the co-op test.

How LiveSplit 1.8.37 behaves (read in its source):
- A game can be in the autosplitter list only once.
- The list downloads a component DLL only if it is missing. Later versions come from the update XML the
  component's factory points to (`XMLURL`), checked at startup; the user is asked. A new file name in the
  list therefore reaches everyone, and a changed DLL under the same name does not.
- Its release says .NET 4.8.1, but its source went back to 4.8 on 1 December 2026 to support Windows 7
  and older Windows 10. So we target 4.8.
- Versions 1.8.15 to 1.8.28 do not ship `System.Memory.dll`, so the shared code avoids `Span`.
- `build.ps1` may set `Platform=x86` for the native projects. The component must stay AnyCPU, or 64-bit
  LiveSplit silently does not load it.
- Checked with a scripted fake game against Fatalis's v1.4.1 release DLL (5 levels each, solo and co-op, with loads,
  deaths and a flickering end screen): splits agreed within 1 ms. Both poll every 15 ms, so both were
  up to 42 ms from the fake game's own time. Then checked in the real game, solo: starts, loads, splits and restarts.
- The overlay from inside the DLL was checked end to end with LiveSplit's own code and a Direct3D test window
  named lcgol.exe: it starts, shows LiveSplit's splits, and stops when unticked or when LiveSplit is killed.
- Updates come from the "latest" release on GitHub, which leaves out pre-releases, so `build.yml` marks tags with a
  "-" as such. The owner wants the LiveSplit integration to be version 2, so it starts at v2.0.0-beta.1.
  LiveSplit compares four numbers: v1.2.3-beta.4 is 1.2.3.4 and v1.2.3 is 1.2.3.1000 (`build.ps1 -Tag`).

### The screen freezing on alt-tab while streaming (28 December 2026, cause not known)
**Where it stands after a third freeze (19:19).** The owner tabbed in and out many times without OBS, with OBS idle (17 resets)
and with OBS recording (10 resets), and all was well. Within 25 s of starting to stream, with the same steps, it froze
again. This time every reset had succeeded: the game ran for 1.5 s and then the render thread waited in
`IDirect3DDevice9::GetBackBuffer` for the lock of the device, called by us as the first thing in the frame. Another thread
had that lock. We use Direct3D on the render thread only, so it was not one of ours; which one it was, is not known.
Ctrl+Alt+Del, restarting the graphics driver and a short press of the power button did not help, only a hard reset.
What sets streaming apart is OBS's Enhanced Broadcasting: five NVENC encoders at once, four of them scaling on the card, where
recording used one. An OBS forum thread describes system freezes with Enhanced Broadcasting and hardware GPU scheduling
(HAGS), which is on here too: https://obsproject.com/forum/threads/184509/ . Driver 610.88, OBS 33.0.3, RTX 5090.
Not tried: streaming without Enhanced Broadcasting, without HAGS, with a newer driver, or without our overlay. So our overlay is not cleared.
The sections below are from before this.

Twice the owner tabbed out of the game while streaming with OBS and the screen froze until the PC was restarted: once
in a level being recorded, once in the main menu. What the logs showed:
- The first froze in the device reset on tabbing back in (18:30:01). OBS and Steam had both logged their part of it,
  2 ms apart; the reset never returned to us. The second has no such line, so it is not known where it froze.
- Windows went on: Discord wrote files 90 s later. No driver error, watchdog report or dump, which a graphics card that
  stops answering leaves. So it looks like programs waiting for each other, but that is not proven.
- In common: OBS streaming (five NVENC encoders with Enhanced Broadcasting) with Game Capture, Steam's overlay and ours,
  hardware GPU scheduling on. Tabbing out while streaming also worked twice. Never tried: streaming without our overlay.

A third time, with a test version and without OBS, the game kept appearing and disappearing instead: every reset failed
with `D3DERR_INVALIDCALL` and the game made a new device each time. After a hard reset Windows takes the game for one it
has never run, so the device starts with the stand-in `Reset` from `apphelp.dll`. Steam hooks that, it is swapped out, and
Steam is then never told of a reset and keeps its video memory. The second freeze had the same swap, so the same loop,
while streaming, may have been behind it. The first did not have it and is still not explained.
Resets that skip the stand-in are now sent through it (`DeviceHooks.NewResetHook`), so that Steam hears of them. This can
only be done while our overlay is in; the game and Steam alone would most likely loop as well, which was not tried.
`OtherOverlay` in the smoke test behaves like Steam and failed in the same way before.
Other programs' functions in the device's table are not hooked: they lead to a function that is, and one of them was unloaded
under our hook in a review. Only Direct3D's own `Reset` is followed.

Since then: each step of a reset is logged as it is taken; `RenderWatch` logs whose code the render thread is in when a
reset takes over 5 s, and closes the game after 30 s to give the screen back; and our video memory is released as soon as
showing a frame fails, not in the reset. `build.ps1 -TestHangs` tries it with programs that hang on purpose.
After the third freeze it also acts when the game hangs outside a reset, and logs the other threads that are in graphics code. Outside a reset the thread must be in the same place in graphics code ten seconds in a row, so a game that
is only busy is left alone. The thread that decides never logs, takes a lock or starts a thread, and another does
the reporting, because the stuck thread may hold any lock. If the reporter does not answer, a game outside a reset gets 60 seconds. Threads are read without stopping them: stopping one
that collects garbage hung the process in a stress test. If the whole graphics system is stuck, closing the game may not help.

## Status

Verified in game: injection, hooks, VSync check, 60 FPS, alt-tab, game exit, the status panel, and the
solo state transitions (load, cutscene, level, end screen, main menu).

Also verified in game (solo): the IL timer for a normal finish, restart, death and quit to menu.

Still to check in game: co-op.

`LCGoL.Overlay.SmokeTest` needs the game closed, because a fullscreen game holds the screen.

A level loaded from its start has a game time of 0; a load after a death does not (seen: 38s). The IL
timer relies on this to tell a restart from a death. A 17.822 load removed run showed 15.075 in game.

Stopping takes effect at the game's next frame, so while the game is in the background the old hooks
remain. A new launch then hooks on top, and the old overlay only passes calls through.

On leaving the end screen the state is briefly `Other`. Harmless.

Also verified in game (solo): run history across restarts, personal best comparison, invalid runs being
excluded, and the spinning indicator at 60 FPS. Every run is recorded as Any%, because All Rewards
cannot be told apart yet. Co-op is still untested.

The full game splitter has been through a complete solo run in game (14 splits). A co-op run records only the
signed in player; the partner's name is needed before co-op times go online.

## Next

1. The LiveSplit steps above.
2. A settings window for people without LiveSplit.
3. All Rewards and practice saves (#12): back up the current save first; check how Steam Cloud reacts.
4. Sub-area splits (#13) and map popups (#2).
5. Port what is still wanted from the old .NET Framework / LiveSplit version, which is on the
   `livesplit-wip` branch.

The smoke test's device reset failed twice in a row on 25 December 2026, then passed three times with
no change to the overlay. The cause was found on 28 December: the first time Windows runs a program, its device's
`Reset` is a function in `apphelp.dll`, and once the overlay is in, Direct3D's own is put back after the first frame. Our
hook was then on a function no longer used, so the fonts were still held at the next reset (`D3DERR_INVALIDCALL`). The
device's `Reset` is now looked at on every frame. `Present` and `EndScene` are not swapped. (Later: what puts it back is
any use of a state block, by the game, Steam or our text, because that rebuilds the device's function table.) `build.ps1` also runs the
smoke test as a program Windows has not seen; running the same copy again always passes.

While looking, two more were fixed: a hook that another program got in the way of was silently absent, and is now tried
again; and one that another program removes later is put back.

## Releases

`.github/workflows/build.yml` builds every push. Pushing a `v*` tag (v1.2.3 or v1.2.3-beta.4) also makes a
GitHub release with the stand-alone zip, the LiveSplit DLL and its update file; with a "-" it is a pre-release. The smoke test does not run there (no graphics card), so run
`build.cmd` with the game closed before tagging.

The owner's autosave pack for practice saves is outside the repository, in their Downloads folder
(`LcGoLARC_*`, one `autosave.lcgolsave` per level). Saves live in `<Steam>\userdata\<id>\35150\remote`.

## Recording level attempts (#9)

Agreed with the owner:

- Videos of level (IL) attempts, during full runs too; no full run videos yet. Audio is required.
- 60 FPS; 1080p by default with 720p as a choice, or Auto by free space (50 GB or more: 1080p; 10 to
  50 GB: 720p; less: no recording).
- Keep the last 3 and the fastest 3 recorded attempts per level, in `Videos\LCGoL\ILs\<level>\Recent` and
  `PBs`. Invalid runs never go in PBs. A video in both can be a hard link.
- Folder limit of 30 GB or a quarter of free space, whichever is less; delete only our own files, Recent
  before PBs. The folder must be choosable (another drive).
- Longest recording by free space: 10 minutes under 50 GB, 20 up to 500 GB, 30 above.
- The last picture of the Level Complete screen is held until it has been up 5 seconds.

The recorder writes to `<folder>\.recording`, and on a finished level the file is moved into the library
(`VideoLibrary`). Only files named as it names them are ever deleted. How the level turned out is sent
when it finishes, ahead of the end of the video, so that quitting from the Level Complete screen still
keeps it. Settings: `RecordVideos`, `VideoResolution` ("Auto", "1080p", "720p"), `VideoFolder`.

Frame times are when the game hands a frame over, which is uneven even with VSync. Using them as they
are showed as stutter in the video: `FramePacer` limits the average rate only, and `VideoTimeline` gives
each frame the next place. Frames are read back only when an event query says the card has them, as OBS
does; waiting instead cost the game 14 ms a frame. OBS's faster route (a texture shared on the card) is
not used, as on a D3D9 game it means patching Direct3D.

How it works: the overlay copies each presented frame (two frames late, so it never waits for the graphics
card) into shared memory (`FrameChannel`). The 64-bit recorder encodes it with Media Foundation and takes
the game's audio alone by process loopback. Its log is `%TEMP%\LCGoLOverlay\recorder.log`.

Everything a recording needs (encoder, sound capture, the game's copy buffers) is created on the loading
screen (`MessageKind.Prepare`), and the recorder encodes real frames as it starts, so that a level does
not begin with first-time work. A restart with no loading screen still creates them at the start.

Present is hooked from the game's own device and swap chain, not `EndScene`, which runs twice a frame.

Loading The Summoning from the main menu, the game shows no frame for about 0.3 s just after the load ends,
with recording off too (measured 27 December 2026), so it is not the recorder. Restarting from the Level
Complete screen showed no such pause. The level timer is already running, so the pause counts.

After a failure in recording (review of PR #18): only a video that was completed is filed; one failing does
not end the recorder; the overlay checks that the recorder's process is alive before each level; and frames
waiting to be sent are called off, not waited for, before their memory is released. A lost device (tabbing
out) skips frames and keeps the video. Only the recorder's side of this has been made to fail in a test.

The MP4 writer never pushes back, so what it is given waits uncompressed (500 MB a second at 1080p60).
Three things keep that small: a pause in the game is filled as it happens and not in one go afterwards;
silence is written when there is no sound, because pictures wait for the sound that goes with them; and
pictures are left out while the encoder is over a second behind. Measured with the recorder's own code: a
20 second pause peaked at 2.4 GB before and 210 MB after. A process that plays nothing still delivers
(silent) sound.

If the game is tabbed out of on the Level Complete screen, the recorder ends and files the video itself once
the result has been up its 5 seconds, as the overlay cannot say so until the game is back.
In the same way it discards an unfinished level that has gone on for longer than a video may be.
