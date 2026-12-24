---
id: BL-688
title: Quote a bytes value inside a map or array in snip data's JSON output
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonValueWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerJsonValueDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-688 — Quote a bytes value inside a map or array in snip data's JSON output

## Goal

`snip data` writes a bytes value inside a map or an array as a quoted string in JSON, as mlr 6.24.0 does.

## Context

Measured by BL-664: `mlr -n --ojsonl put 'end{emit1 {"a":{"x":[bytes("xy")]}}}'` gives `{"a": {"x": ["7879"]}}`, and snip gives `7879` without quotes. `JsonValueWriter.IsString` leaves out `MillerValueKind.Bytes`. Measure a bytes value that is a field of its own, and `--jvquoteall`, too.

## Acceptance criteria

- [x] The command in Context, and a bytes value in a field of its own, match mlr 6.24.0 in JSON and JSON Lines.
- [x] A unit test of the JSON writer pins both.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- BL-633 had already made `JsonValueWriter` quote bytes (commit f796a952), after BL-664 measured this and before this task was claimed. The command in Context matched mlr at the claim. This task pins it with unit and differential tests, in every JSON path.
- Bytes match mlr as a field, in maps and arrays, empty, through emit, tee, dump, print, redirects and `json_stringify` (mlr 6.24.0 has no `json_encode`), with each JSON flag, coloured, and in YAML.
- One value differed in the writer: an absent in an array under `--jvquoteall`, which mlr writes as `"(absent)"` and snip wrote as `""`. Fixed here.
- mlr itself writes `+Inf`, `-Inf`, `NaN` and `(error)` without quotes, which is not JSON; snip matches.
- Outside the writer: BL-867 (`flatten` as the last verb), BL-868 (redirected emit under `--no-auto-flatten`); an absent without `--jvquoteall` is BL-720, whose Notes have the new measurements.
- Touches widened with a new differential test file, which no task in Doing names.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a469a730 0cfe8ad2 45a3a303.
- 2026-12-24: Doing -> Done. Bytes are quoted in all of snip data's JSON output as in mlr 6.24.0, pinned by tests, and an absent under --jvquoteall is written as (absent).
