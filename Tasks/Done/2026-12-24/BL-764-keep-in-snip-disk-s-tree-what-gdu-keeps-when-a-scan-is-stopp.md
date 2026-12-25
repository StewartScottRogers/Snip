---
id: BL-764
title: Keep in snip disk's tree what gdu keeps when a scan is stopped
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-538]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/RescanActionTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-764 — Keep in snip disk's tree what gdu keeps when a scan is stopped

## Goal

When Esc or Ctrl+C stops a scan in `snip disk`'s terminal UI, the tree holds the directories and roots gdu 6.0.0 keeps, for the first scan and for `r`.

## Context

Measured by BL-538 (2026-12-23, pinned gdu 6.0.0, Windows pseudo-terminal, `--sequential`, a tree of 40 directories with 400 in each, Esc pressed as soon as the progress box shows):

- gdu keeps every directory it had found, also those it had not read, as rows of 0 B (`/a39` and the others; each adds 512 B to the apparent size). Snip leaves those out, because `DirectoryScan` asks the filter about a subdirectory only when its turn comes, and a stopped `ScanProgressFilter` refuses it.
- Over several roots, gdu leaves out the roots it had not started. Snip lists them with 0 B. A later `r` at `(multiple)` then scans only the roots gdu kept: with one left, gdu lists that root itself, not `(multiple)`.

gdu's `pkg/analyze/walk.go` (`walkDir`) and `internal/session/session.go` (`Scan`, `walk`) at v6.0.0 (MIT) show both. Where a scan is when it stops depends on the machine, so compare which kinds of row are there, not their number.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a scan the user stops shows it, and such a listing is incomplete in gdu too. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins that a directory found but not read when the scan was stopped is listed as an empty one.
- A unit test pins that a root not started when the scan was stopped is not listed, and what `r` lists after that.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a scan the user stops shows it, and such a listing is incomplete in gdu too.
