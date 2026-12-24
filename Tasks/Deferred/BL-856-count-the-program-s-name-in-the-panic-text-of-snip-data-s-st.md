---
id: BL-856
title: Count the program's name in the panic text of snip data's stats1 -w and top -n without a value
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Parsing/VerbArgumentCursor.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-856 — Count the program's name in the panic text of snip data's stats1 -w and top -n without a value

## Goal

`snip data top -n` and `snip data stats1 -w`, with no value after the flag, print the same panic line as mlr 6.24.0.

## Context

Found by BL-661, which compared every verb's panics with snip. Measured: `mlr top -n` prints `panic: runtime error: index out of range [3] with length 3`, and snip `[2] with length 2`; `mlr stats1 -a p50 -f x -w` prints 7 and snip 6. Both exit 2. mlr counts its own name as the first word (ADR-0124). `VerbArgumentCursor` of `Snip.Miller.Verbs.Stats` leaves it out; the other verbs' cursors count it.

## Acceptance criteria

- [ ] Differential cases of `top -n` and `stats1 -a p50 -f x -w` without a value match mlr 6.24.0 in exit code, output and first line of standard error.
- [ ] A unit test in `Snip.Miller.Verbs.Stats.UnitTests` pins both lines; dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the library.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
