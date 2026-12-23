---
id: BL-343
title: Follow a symbolic link given as a gdu root and report broken links under -L as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-100]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanRoots.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/ScanRootsTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-343 — Follow a symbolic link given as a gdu root and report broken links under -L as gdu does

## Goal

`snip disk -npa <link>` lists a symbolic link given as a root by its target's size, and `snip disk -npaL <dir>` reports each broken link below it on stderr and leaves it out, both as gdu 6.0.0 does.

## Context

Measured by BL-134 (2026-12-18, pinned Linux gdu in WSL, empty `--config-file`, fixture of BL-134's `bl134-compare.sh`: `v/rel -> real.txt` 100 bytes, `v/broken -> nothere.txt`, `v/odd -> "we ird\tname"`):
- `gdu -npa v/rel` prints `    100 B rel` (the root is followed); snip prints `      8 B rel` (the link's own size).
- `gdu -npaL v` writes `gdu: cannot access '<abs>/v/broken': No such file or directory` (and the same for `odd`) to stderr, in name order, and lists neither; snip lists them as `@      11 B broken -> nothere.txt`. gdu's `resolveFile` returns `followSymlink`'s error, which makes the directory one read with errors.
- On Windows gdu.exe's `-L` fails differently (`cannot access ... The system cannot find the file specified.` even for a good relative link): measure it before pinning a Windows test.
Start at `pkg/analyze/entry.go` and `symlink.go` (MIT, tag v6.0.0), `ScanRoots.cs` and `DirectoryScan.Follow`.

## Acceptance criteria

- [ ] A unit test pins `    100 B rel` for a root link to a 100-byte file (as measured).
- [ ] A unit test pins the `cannot access` stderr line and the left-out entry for a broken link under `-L` on Linux (as measured).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a6931f7f 0db311fe 45a3a303.
