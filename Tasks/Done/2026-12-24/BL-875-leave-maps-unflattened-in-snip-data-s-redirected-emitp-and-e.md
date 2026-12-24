---
id: BL-875
title: Leave maps unflattened in snip data's redirected emitp and emit under --no-auto-flatten
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNestedValueTextDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-875 — Leave maps unflattened in snip data's redirected emitp and emit under --no-auto-flatten

## Goal

`emit` and `emitp` with a redirect leave a map field unflattened under `--no-auto-flatten`, as mlr 6.24.0 does.

## Context

Found by BL-688. Measured: `mlr -n --oxtab --no-auto-flatten put 'end{emit > stdout, mapsum({"c":2},{"a":{"b":1}})}'` writes the field `a` with the map's multi-line JSON, and snip writes `a.b 1`. `emitp > stdout, {"c":2,"a":{"b":1}}` differs alike. Without the redirect, without the flag, and with `tee` or `emitf`, both programs agree. `MillerRedirectRecordWriters.Create` passes `autoFlatten: true` whatever the option says.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a redirected emit of a map with --no-auto-flatten shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test runs both commands in Context, with and without `--no-auto-flatten`, and matches mlr 6.24.0.
- A unit test pins the redirect's writer under `--no-auto-flatten`.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a redirected emit of a map with --no-auto-flatten shows it.
