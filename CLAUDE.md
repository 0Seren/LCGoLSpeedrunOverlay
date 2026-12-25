# LCGoL Speedrun Overlay

Stand-alone rewrite on the `standalone` branch, under `src/` (C#, .NET 11). The other top-level project
folders are the old .NET Framework / LiveSplit version, kept for reference until the port is finished.

Read before changing anything:

- `src/README.md`: architecture and the rules each layer follows.
- `docs/NOTES.md`: decisions, lessons learned, open items. Add to it when you learn something that
  the code does not show.

Build and verify with `src\build.cmd` (or `pwsh src\build.ps1`) (unit tests, publish, smoke test against a real D3D9 device).

Commit checkpoints when it makes sense. Push only when asked.
