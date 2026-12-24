---
id: BL-771
title: Read a directory named as snip data's input as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-701]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-771 — Read a directory named as snip data's input as mlr does

## Goal

`snip data` answers a directory named as an input with mlr 6.24.0's output and exit code for each input format.

## Context

Found in BL-701, measured with mlr 6.24.0 on Windows, where `sub` is an empty directory. mlr opens it and only reading fails:

- `mlr cat sub` (DKVP) and `mlr cat file://sub` print nothing, exit 0. snip prints `mlr: read sub: Incorrect function.`, exit 1.
- JSON and XTAB name the error in mlr as well. CSV writes empty records for ever in mlr; snip must end instead, as `KnownDifferences.txt` says of damaged CSV.

`MillerDiskFiles.OpenInput` throws the read error when it opens. Since BL-701 every reader treats an `IOException` while reading as mlr does, so a stream whose `Read` throws that error should be enough. The Linux text (`read sub: is a directory`) was not measured.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a directory named as input is a mistake, and snip says so. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares `cat sub` with mlr for DKVP, NIDX, TSV, JSON and XTAB input, byte for byte.
- A unit test pins that CSV input from a directory ends.
- dotnet build is clean and the fast tests are green.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): a directory named as input is a mistake, and snip says so.
