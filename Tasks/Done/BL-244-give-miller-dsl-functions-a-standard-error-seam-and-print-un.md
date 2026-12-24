---
id: BL-244
title: Give Miller DSL functions a standard-error seam and print unflatten's empty-piece warning
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-191]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerFunctionContext.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections/FlattenFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/MillerFunctionContextTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Collections/FlattenFunctionsTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-244 — Give Miller DSL functions a standard-error seam and print unflatten's empty-piece warning

## Goal

unflatten prints mlr 6.24.0's warning on standard error, once per field name, for a field name that holds the separator but has an empty piece (`a..b`, `.c`, `d.`), through a standard-error seam on MillerFunctionContext.

## Context

Found in BL-191 (ADR-0102). Measured: `mlr -n put 'end{print unflatten({"a..b":1},".")}'` writes
`mlr: field name "a..b" contains separator "." but cannot be auto-unflattened; treating as a literal string. Use --no-auto-unflatten to suppress this warning.`
on stderr (Go `pkg/mlrval/mlrmap_flatten_unflatten.go`, `warnedUnflattenFieldNames`: once per name per process) and keeps the field as a literal. MillerFunctionContext has no standard-error seam yet; add one (a TextWriter or a small interface) without reading Console directly.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a warning on standard error is missing; the records are mlr's. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- MillerFunctionContext exposes a standard-error seam, and unflatten writes mlr's measured warning there once per field name.
- Unit tests pin the warning text measured from the pinned mlr 6.24.0, including that a second call with the same name does not repeat it.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a warning on standard error is missing; the records are mlr's.
