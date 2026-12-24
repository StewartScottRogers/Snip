---
id: BL-777
title: Word a root or log file whose name Windows does not allow as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/GoErrorText.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanRoots.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/GoErrorTextTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/ScanRootsTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-777 — Word a root or log file whose name Windows does not allow as gdu does

## Goal

A root or `--log-file` whose name Windows refuses gives the error text of gdu 6.0.0.

## Context

Measured on Windows while delivering BL-567; the exit code is 1 in both programs, and only the text differs.

- A root that is one tab: gdu prints `Error: CreateFile <directory>\<tab>: The filename, directory name, or volume label syntax is incorrect.`, snip `Error: GetFileAttributesEx <directory>\<tab>: The system cannot find the file specified.`
- `--log-file ' '`: gdu prints `Error: opening log file: open  : The system cannot find the path specified.`, snip ends the same line with `cannot find the file specified.`

Other characters Windows does not allow in a name (`|`, `?`, `*`, `<`, `>`, `"`) are unmeasured and probably read as the tab does.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the words of an error differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- On Windows a root of one tab, and one holding each other character that a name may not hold, prints what the pinned gdu prints.
- On Windows `--log-file ' '` prints what the pinned gdu prints.
- Unit tests cover the texts; dotnet build is clean and the fast tests are green.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the words of an error differ.
