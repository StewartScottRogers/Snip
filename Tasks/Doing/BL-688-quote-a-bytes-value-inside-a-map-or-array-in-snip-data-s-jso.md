---
id: BL-688
title: Quote a bytes value inside a map or array in snip data's JSON output
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonValueWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Json]
requirement: none
created: 2026-12-23
completed:
---
# BL-688 — Quote a bytes value inside a map or array in snip data's JSON output

## Goal

`snip data` writes a bytes value inside a map or an array as a quoted string in JSON, as mlr 6.24.0 does.

## Context

Measured by BL-664: `mlr -n --ojsonl put 'end{emit1 {"a":{"x":[bytes("xy")]}}}'` gives `{"a": {"x": ["7879"]}}`, and snip gives `7879` without quotes. `JsonValueWriter.IsString` leaves out `MillerValueKind.Bytes`. Measure a bytes value that is a field of its own, and `--jvquoteall`, too.

## Acceptance criteria

- [ ] The command in Context, and a bytes value in a field of its own, match mlr 6.24.0 in JSON and JSON Lines.
- [ ] A unit test of the JSON writer pins both.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a469a730 0cfe8ad2 45a3a303.
