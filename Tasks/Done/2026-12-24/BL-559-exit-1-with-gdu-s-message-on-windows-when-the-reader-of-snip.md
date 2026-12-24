---
id: BL-559
title: Exit 1 with gdu's message on Windows when the reader of snip disk -o- has gone
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-492]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/Snip.Gdu.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0192-snip-ends-a-command-when-the-reader-of-its-output-has-gone.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-559 — Exit 1 with gdu's message on Windows when the reader of snip disk -o- has gone

## Goal

On Windows, `snip disk -o- many | head -c 10` prints gdu's error and exits 1, as gdu 6.0.0 does.

## Context

ADR-0192 holds the measurement: `Error: scanning dir: write /dev/stdout: The pipe has been ended.` and exit 1, where `gdu -n` exits 0 without a word. `GduDiskRun` writes the export; a gone reader throws `OutputReaderGoneException` (ADR-0191), which `Snip.Console` turns into exit 0. See how `JqCommand` does it for `snip json`. Off Windows gdu ends with 141 either way (BL-558).

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the exit code after the reader has gone differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- On Windows, `snip disk -o-` whose reader has gone writes gdu's message on standard error and exits 1, pinned by a unit test in Snip.Gdu.UnitTests.
- `snip disk -n` whose reader has gone still exits 0 on Windows without a message.
- ADR-0192 and the KnownDifferences.txt line tagged BL-552 say what now happens or are removed.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the exit code after the reader has gone differs.
