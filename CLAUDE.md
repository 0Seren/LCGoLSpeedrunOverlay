# LCGoL Speedrun Overlay

A stand-alone in-game overlay in C# on .NET 11. The solution is at the root with one folder per
project. The old .NET Framework / LiveSplit version is only on the `livesplit-wip` branch.

Read before changing anything:

- `README.md`: architecture and the rules each layer follows.
- `docs/NOTES.md`: decisions, lessons learned, open items. Add to it when you learn something that
  the code does not show.

Build and verify with `build.cmd` (or `pwsh build.ps1`) (unit tests, publish, smoke test against a real D3D9 device).

Commit checkpoints when it makes sense. Push only when asked.
