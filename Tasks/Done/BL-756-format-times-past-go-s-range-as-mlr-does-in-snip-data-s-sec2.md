---
id: BL-756
title: Format times past Go's range as mlr does in snip data's sec2gmt
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-756 — Format times past Go's range as mlr does in snip data's sec2gmt

## Goal

`snip data` gives the bytes of mlr 6.24.0 for `sec2gmt` of a time beyond what 64 bits of seconds or Go's calendar hold.

## Context

Found in BL-672; no flag is needed. Measured, mlr then snip: `sec2gmt(9223372036854775807)` and `sec2gmt(1e300)` give `292277026304-08-26T15:42:51Z`, then `292277026596-12-04T15:30:07Z`; `sec2gmt(-1e19)` gives `292277026304-08-26T15:42:50Z`, then `-292277022657-01-27T08:29:52Z`. `sec2gmt(9e18)` is the same in both. Go adds its epoch offset to the seconds, which wraps.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: no ordinary time lies 292 thousand million years away. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares `sec2gmt` of 9223372036854775807, 1e19, -1e19, 1e300 and 9e18 with mlr 6.24.0.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): no ordinary time lies 292 thousand million years away.
