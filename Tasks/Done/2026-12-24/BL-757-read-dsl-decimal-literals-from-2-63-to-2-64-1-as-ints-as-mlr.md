---
id: BL-757
title: Read DSL decimal literals from 2^63 to 2^64-1 as ints as mlr does in snip data
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslLiterals.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/Compilation]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-757 — Read DSL decimal literals from 2^63 to 2^64-1 as ints as mlr does in snip data

## Goal

A decimal literal from 9223372036854775808 to 18446744073709551615 in a `put` or `filter` expression is an int with those 64 bits, as in mlr 6.24.0, not an error.

## Context

Found in BL-672; no flag is needed. Measured: `put 'end{print typeof(18446744073709551615); print 18446744073709551615 + 1}'` prints `int` and `0` in mlr, while snip stops with `Internal coding error detected at file leaves.go line 393`, exit 1. mlr stops that way only from 18446744073709551616. A field with such a value is a float in both. `DslLiterals` makes the value.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: snip stops with an error, and only for numbers above 9223372036854775807 written in the expression. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares `print`, `typeof` and `+ 1` of the literals 9223372036854775808, 18446744073709551615 and 18446744073709551616 with mlr 6.24.0.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): snip stops with an error, and only for numbers above 9223372036854775807 written in the expression.
