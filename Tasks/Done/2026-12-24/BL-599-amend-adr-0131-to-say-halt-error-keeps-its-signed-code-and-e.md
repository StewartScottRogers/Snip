---
id: BL-599
title: Amend ADR-0131 to say halt_error keeps its signed code and -e exits with its absolute value
priority: Low
assignee: Claude
pipeline: docs
depends-on: [BL-345]
touches: [Documentation/Planning/Decisions/ADR-0131-jq-core-builtins-reach-the-host-through-a-process-host-and-halt-by-exception.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-599 — Amend ADR-0131 to say halt_error keeps its signed code and -e exits with its absolute value

## Goal

ADR-0131's decision 2 describes `halt_error`'s code as the code now carries it.

## Context

BL-345 replaced `JqHalt.ExitCode` with `JqHalt.Code`: the argument truncated to an integer with its sign kept
(`int.MinValue` when out of range or not-a-number). `JqRun.ExitCode` turns it into the exit code: without `-e` a negative
code gives 0, with `-e` its absolute value. ADR-0131 still says `JqHalt` carries the exit code and states only
the rule without `-e`. BL-345 left it because BL-501, in Doing, held `Documentation/Planning/Decisions`.
The measurements are in BL-345's Notes.

## Acceptance criteria

- [x] BL-870 holds this task's work and criteria.

## Notes

Merged into BL-870 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- ADR-0131 has a dated amendment naming `JqHalt.Code` and giving the exit code rule with and without `-e`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: c446e236.
- 2026-12-24: Doing -> Done. Not built: merged into BL-870 (ADR-0395, BL-928).
