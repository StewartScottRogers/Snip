---
id: BL-560
title: Let a command of fd -x or -X fail when the reader of the output has gone, as fd does with one thread
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-492]
touches: [Original/Fd/Snip.Fd.Exec.UnitLibrary/ProcessCommandLauncher.cs, Original/Fd/Snip.Fd.Exec.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/TextWriterByteStream.cs, Original/Fd/Snip.Fd.UnitTests/TextWriterByteStreamTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-560 — Let a command of fd -x or -X fail when the reader of the output has gone, as fd does with one thread

## Goal

`snip find . dir -j1 -x echo | head -c 1` exits 1, as fd 10.5.2 does.

## Context

Measured on Windows and Linux (ADR-0192): fd with one thread hands its own standard output to the command, whose write fails once the reader has gone, so the command fails and fd exits 1; every command still runs. `-X cat` exits 1 the same way, `-X echo` 0 when its output went out in one write. With several threads fd holds each command's output and exits 0. `ProcessCommandLauncher` reads each command's output itself, and `TextWriterByteStream` drops it once the reader has gone, so the commands never fail. Closing the command's output pipe at the first failed write, when output is passed through, would give the command the same error.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the exit code after the reader has gone differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- With the reader gone, `snip find . dir -j1 -x echo` and `-X cat` with more output than a pipe holds exit 1, and `-x echo` on several threads exits 0, as measured from fd.
- Every command of `-x` still runs after the reader has gone, pinned by a test.
- ADR-0192 and the KnownDifferences.txt line tagged BL-553 say what now happens or are removed.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the exit code after the reader has gone differs.
