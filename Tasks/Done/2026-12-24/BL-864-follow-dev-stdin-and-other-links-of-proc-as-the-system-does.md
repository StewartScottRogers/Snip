---
id: BL-864
title: Follow /dev/stdin and other links of /proc as the system does in snip disk
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-676]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Unix, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-864 — Follow /dev/stdin and other links of /proc as the system does in snip disk

## Goal

On Linux, `snip disk /dev/stdin` with a pipe on standard input answers as gdu 6.0.0 does.

## Context

Measured on Linux (BL-676): `echo hi | gdu -np /dev/stdin` prints `gdu: cannot read directory '/dev/stdin': Not a directory` and exits 0;
`snip disk` prints `Error: stat /dev/stdin: no such file or directory` and exits 1. `/proc/self/fd/0` is a link the system follows without
its text, `pipe:[N]`, which `FinalLinkTargetPath` looks for as a path. With a file on standard input both print the same. A `stat` that
follows links would tell what is there.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: nobody asks for the size of standard input in ordinary use. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- On Linux, `snip disk -np /dev/stdin` with a pipe on standard input prints what the pinned gdu prints, on both streams, with its exit code, in a differential test.
- A link that leads nowhere or back to itself is still reported as before.
- Measure-CodeQuality.ps1 passes for Snip.Gdu.Scanner.UnitLibrary.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): nobody asks for the size of standard input in ordinary use.
