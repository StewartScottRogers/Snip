---
id: BL-1003
title: Start rg's programs on Windows with the path and the name given apart
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/CLAUDE.md, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.IntegrationTests/SystemChildProcessStarterTests.cs, Shared/ProgramStart, Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests/MillerProgramSearchTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-27
completed: 2026-12-28
---
# BL-1003 — Start rg's programs on Windows with the path and the name given apart

## Goal

A program that `snip search` starts on Windows sees as its own name what rg gives it, and nothing can take its place between the search and the start.

## Context

The rest of BL-920 after BL-999 and BL-1000 (ADR-0557, ADR-0567): `RipgrepProcessStart` alone still gives `Process.Start` a `ProgramStartName`, which can be a bare name. `Snip.ProgramStart.WindowsSpawn` takes the file and the command line apart. Measure what rg gives `--pre` and a `-z` program first.

## Acceptance criteria

- [x] A program that rg starts on Windows from a quoted directory of `PATH` sees the same command line as from the pinned rg.
- [x] No port gives `Process.Start` a name without a directory.

## Notes

- ADR-0569. Measured on Windows with rg 16.0.0, fd 10.5.2 and mlr 6.24.0 and a program that prints its command line: `--pre`, `-z`,
  `--hostname-bin` and batch files, and `system` and `exec`, give the same lines as the upstream.
- BL-755 moved rg's start to `WindowsSpawn` while this ran. Fixed on top of it: a NUL in a `--pre` from a configuration file had no refusal, a quote there gave error 123 where rg gives the system's; fd and rg quote
  only an empty argument or one with a space or tab.
- `touches` widened: `snip data`'s `exec` still gave `Process.Start` a bare name (criterion 2), and `WindowsSpawnTexts` is shared.
  `Snip.Ripgrep.Searcher.UnitLibrary/CLAUDE.md` is inside a folder BL-755 names; only its "Starting programs" lines changed.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep deferred tasks in the backlog; BL-920 waits on this one
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8bb37335 dc5384f9.
- 2026-12-28: Doing -> Done. rg's command lines match; BL-755 had moved the start itself, this fixed quoting, NUL and quote refusals, and snip data's exec (ADR-0569).
