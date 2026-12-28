---
id: BL-998
title: Start the programs that .NET's Process still starts on Linux and macOS through UnixSpawn
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/ProgramStart, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Fd/Snip.Fd.Exec.UnitTests, Original/Bat/Snip.Bat.UnitLibrary/Pager, Original/Bat/Snip.Bat.UnitLibrary/Diagnostics/BatDiagnosticReport.cs, Original/Bat/Snip.Bat.UnitTests/Pager, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Execution/FzfBecomeCommand.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests, Original/Fzf/Snip.Fzf.UnitLibrary/FzfPopupBecome.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfPopupRunTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-998 — Start the programs that .NET's Process still starts on Linux and macOS through UnixSpawn

## Goal

On Linux and macOS a program that fd, bat, fzf or gdu starts sees as its own name what the upstream gives it, and nothing can take its place between the search and the start.

## Context

Part of BL-920, split for size. `Snip.ProgramStart.UnixSpawn` (ADR-0544) takes the file and `argv[0]` apart; fzf's process groups and gdu's detached starts use it already. Still on `Process`: fd's commands, bat's pager, fzf's children without a group of their own (also through `/bin/sh` for the terminal) and gdu's waited-for programs. Each needs pipes or the terminal's streams and a wait with `waitpid`, as Miller's `UnixCommandStart` does it.

## Acceptance criteria

- [x] A program that fd, bat, fzf and gdu each start on Linux from a `PATH` directory that another directory comes before sees the same `argv[0]` as from the upstream.
- [x] No port gives `Process.Start` a name without a directory off Windows.
- [x] Each port keeps a unit test that a refused call starts nothing, and the Integration tests of the changed ports pass on Linux.

## Notes

- ADR-0563. Every start off Windows is now `UnixSpawn` (`SpawnedProgram`), with the file and `argv[0]` apart; `ByteKeepingCommandLine` is gone.
- Measured on Linux (glibc 2.41) with fd 10.5.2, bat 0.27.0, rg 16.0.0, fzf 0.76.0 and gdu 6.0.0 against snip: programs started from `PATH` print the same `argv[0]`, and scripts the same `$0`. gdu: shell and `--trash-command`.
- `touches` widened: rg gave `Process.Start` bare names too (criterion 2, BL-1001 does not name these files), fzf has to say which start is `become`, and tests and documents.
- macOS was not run here; CI runs it.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 85a49208 f6acb796 3755f167.
- 2026-12-27: Doing -> Done. Every program fd, bat, fzf, gdu and rg start on Linux and macOS goes through UnixSpawn and sees the name the upstream gives it (ADR-0563)
