---
id: BL-558
title: End snip's commands with exit code 141 off Windows when the reader of the output has gone
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-492, BL-293]
touches: [Hosts/Snip/Snip.Console/Program.cs, Hosts/Snip/Snip.Console.UnitTests/ProgramTests.cs, Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0192-snip-ends-a-command-when-the-reader-of-its-output-has-gone.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-558 — End snip's commands with exit code 141 off Windows when the reader of the output has gone

## Goal

On Linux and macOS, `snip disk`, `list`, `fuzzy`, `csv` and `duplicates` exit 141 when the program reading their output has gone, as a shell reports for their upstreams.

## Context

ADR-0192 holds the measurements: SIGPIPE ends gdu, eza, fzf, csvkit and duff there. `Program.RunWhileOutputIsRead` gives 0 on every platform, because bat exits 0 everywhere and BL-293 held `Snip.Bat.UnitLibrary` when BL-492 was done. `snip json` and `snip data` already exit 141 themselves.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the exit code after the reader has gone differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Off Windows, `Program.RunWhileOutputIsRead` gives 141 when the reader has gone, and still 0 on Windows, each pinned by a unit test.
- `snip view` exits 0 on every platform when the reader has gone, pinned by a unit test in Snip.Bat.UnitTests.
- ADR-0192 and the KnownDifferences.txt line tagged BL-551 say what now happens or are removed.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the exit code after the reader has gone differs.
