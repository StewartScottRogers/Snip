---
id: BL-860
title: Count the program's name in the panic text of snip data's stats1 -w and top -n without a value
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Parsing/VerbArgumentCursor.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-860 — Count the program's name in the panic text of snip data's stats1 -w and top -n without a value

## Goal

`snip data top -n` and `snip data stats1 -w`, with no value after the flag, print the same panic line as mlr 6.24.0.

## Context

Found by BL-661, which compared every verb's panics with snip. Measured: `mlr top -n` prints `panic: runtime error: index out of range [3] with length 3`, and snip `[2] with length 2`; `mlr stats1 -a p50 -f x -w` prints 7 and snip 6. Both exit 2. mlr counts its own name as the first word (ADR-0124). `VerbArgumentCursor` of `Snip.Miller.Verbs.Stats` leaves it out; the other verbs' cursors count it.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a number in the text of a panic differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Differential cases of `top -n` and `stats1 -a p50 -f x -w` without a value match mlr 6.24.0 in exit code, output and first line of standard error.
- A unit test in `Snip.Miller.Verbs.Stats.UnitTests` pins both lines; dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the library.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a number in the text of a panic differs.
