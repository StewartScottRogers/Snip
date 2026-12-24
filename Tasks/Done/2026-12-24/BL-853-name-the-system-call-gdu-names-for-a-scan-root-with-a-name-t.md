---
id: BL-853
title: Name the system call gdu names for a scan root with a name too long for Windows in snip disk
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/GoErrorText.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/GoErrorTextTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-853 — Name the system call gdu names for a scan root with a name too long for Windows in snip disk

## Goal

`snip disk` gives gdu 6.0.0's error for a scan root whose name is longer than a file system takes.

## Context

Found by BL-671. On Windows, a root of 300 letters gives `Error: CreateFile PATH: The filename, directory name, or volume label syntax is incorrect.` in gdu 6.0.0 and `Error: GetFileAttributesEx PATH: ...` in snip; both exit 1. For 250 letters gdu says `GetFileAttributesEx PATH: The system cannot find the file specified.` Linux is not measured.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the words of an error differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential case with a root of 300 letters matches gdu on Windows and on Linux.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the words of an error differ.
