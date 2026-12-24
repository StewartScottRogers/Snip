---
id: BL-863
title: Treat NUL and a named pipe given as snip disk's root on Windows as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-676]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanRoots.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Windows]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-863 — Treat NUL and a named pipe given as snip disk's root on Windows as gdu does

## Goal

On Windows, `snip disk` given `NUL` or a named pipe as a root answers as gdu 6.0.0 does.

## Context

Measured on Windows (BL-676, which changed nothing there):

| Root | gdu 6.0.0 | `snip disk` |
|---|---|---|
| `NUL`, `\\.\NUL` | `gdu: cannot read directory '\\.\NUL': Incorrect function.`, exit 0; `512 B \\.\NUL\` with `-a --depth 1`; refused with `-o` as a file is | `Error: GetFileAttributesEx \\.\NUL: The system cannot find the path specified.`, exit 1 |
| a missing `\\.\pipe\x` | `Error: GetFileAttributesEx \\.\pipe\x: The system cannot find the file specified.`, exit 1 | the same with `path` for `file` |
| a pipe with one free instance | `gdu: cannot read directory '...': All pipe instances are busy.`, exit 0 | `1 B x`, exit 0 |

Asking for a pipe's status connects to it for a moment on Windows, in gdu as in snip.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: nobody asks for the size of NUL or of a pipe in ordinary use. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- On Windows, `snip disk -np`, `-npa --depth 1` and `-np -o -` on `NUL` and on a missing pipe print what the pinned gdu prints, on both streams, with its exit code, in a differential test.
- A pipe with a free instance is listed as no file, and no run waits on one, in a test.
- Measure-CodeQuality.ps1 passes for Snip.Gdu.Scanner.UnitLibrary.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): nobody asks for the size of NUL or of a pipe in ordinary use.
