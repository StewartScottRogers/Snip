---
id: BL-881
title: Word a refused lstat and a socket given to snip disk's --db, -l and --write-config as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduTruncatedFile.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTruncatedFileTests.cs, Original/Gdu/Snip.Gdu.Storage.UnitLibrary/DatabasePathCheck.cs, Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabasePathCheckTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-881 — Word a refused lstat and a socket given to snip disk's --db, -l and --write-config as gdu does

## Goal

`snip disk` prints gdu 6.0.0's words when the system refuses to describe the `--db` path, and when `-l` or `--write-config` names a socket.

## Context

Measured on Linux as an ordinary user (BL-861). Both programs exit 1 and change nothing; only the text differs:

- `-np --db closed/x t`, `closed` without permissions: gdu prints `Error: checking the database: lstat closed/x: permission denied`, Snip
  `Error: creating sqlite analyzer: unable to open database file (14)`. With `-r`: `stat closed/x: permission denied`, Snip `no such file or directory`.
- `-l sock` and `--write-config --config-file sock`: gdu ends with `open sock: no such device or address`, Snip with .NET's `No such device or
  address : '<absolute path>'`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the words of an error differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The four command lines print what the pinned gdu prints on Linux, in a differential test that does not run as root.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the words of an error differ.
