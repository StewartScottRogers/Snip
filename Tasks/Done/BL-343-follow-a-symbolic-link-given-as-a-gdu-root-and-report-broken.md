---
id: BL-343
title: Follow a symbolic link given as a gdu root and report broken links under -L as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-100]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading/ScanProgressFilter.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading/ScanProgressFilterTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion/LinkedRootDeletionTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/ScriptedTerminal.cs, Original/Gdu/Snip.Gdu.UnitTests/FixedTimeProvider.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0214-snip-disk-follows-a-link-given-as-a-root-and-reports-broken-links-as-gdu-does.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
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

- [x] A unit test pins `    100 B rel` for a root link to a 100-byte file (as measured).
- [x] A unit test pins the `cannot access` stderr line and the left-out entry for a broken link under `-L` on Linux (as measured).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Touches widened (none named by another task in Doing; BL-501 holds only `GduOutputFile.cs` and the project file in Snip.Gdu.UnitLibrary): .NET's link resolution threw on a loop and misread links to directories, the type filter must run before a link is followed, and the command asked the time filter about the link instead of its target.
- Measured gdu 6.0.0 on Linux (container, 44 command lines) and Windows (22). On Windows a good relative link works under `-L`; the failure BL-134 saw did not occur. Findings and decisions: ADR-0214.
- Rebased over BL-344: a listed junction stays a file of no bytes, and one given as the root is followed, as gdu.exe does. A mounted volume given as the root needed its own fix: .NET leaves `\\?\` out of its target.
- Deletion below a followed root, measured with gdu.exe in a pseudo-terminal: it changes only the selected item, in the directory the root leads to, and never goes through a link or junction below it. Snip leaves the same files on disk, so nothing had to be refused. Emptying a listed link was measured on a symbolic link only; the tests cover a junction. Pinned by `LinkedRootDeletionTests`.
- A coverage run hung in Snip.Gdu.UnitTests: a memory dump showed the UI asking "Do you really want to quit?", which it does after a scan of three seconds, to a scripted terminal that only types q. It came from the real clock on a busy PC, not from links, so `ScriptedTerminal` now has a clock that stands still.
- The same 44 and 22 command lines through the final Snip build: every line matches except unreadable directories (0 bytes and Go's whole error text in Snip, 512 bytes and the reason alone in gdu), which predates this task and is filed on its own.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a6931f7f 0db311fe 45a3a303.
- 2026-12-22: Doing -> Done. A root link is followed and a broken link under -L is reported as gdu 6.0.0 does; affected tests, quality gates and gdu differential tests pass
