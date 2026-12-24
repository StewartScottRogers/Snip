---
id: BL-874
title: Compare snip data again when mlr loses the race for a pipe that is just full
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-874 — Compare snip data again when mlr loses the race for a pipe that is just full

## Goal

`Run_CommandReadsNothingAndThePipeIsJustFull_EndsAsMlr` does not fail because mlr answered otherwise than it usually does.

## Context

Found by BL-688. In one run of the whole Miller differential suite in a busy Linux container, after 2 minutes 1 second, mlr ended `put 'end{printn | "exit 0", leftpad("x", 65536, "x")}'` with exit code 1 and `mlr: write |1: broken pipe`, and snip with 0. Run alone right after, the test passed 3 times of 3. Likely cause, not proven: the command ends before mlr has written the 65,536 characters. BL-859 handles a like fault of mlr's in the `head` cases.

## Acceptance criteria

- [x] BL-872 holds this task's work and criteria.

## Notes

- 2026-12-24: see BL-872, the same test with snip reported as the side that got the broken pipe. Close this one if BL-872 settles both.

Merged into BL-872 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- The cause is measured and written under Notes.
- The test passes in 20 runs of 20 on Linux with the processor busy, and still fails when snip's answer is not one mlr gives.
- dotnet build is clean and the fast tests are green.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 596ccd37.
- 2026-12-24: Doing -> Done. Not built: merged into BL-872 (ADR-0395, BL-928).
