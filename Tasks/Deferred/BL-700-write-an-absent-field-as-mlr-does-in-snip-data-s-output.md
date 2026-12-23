---
id: BL-700
title: Write an absent field as mlr does in snip data's output
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-700 — Write an absent field as mlr does in snip data's output

## Goal

A field whose value is absent comes out of `snip data` as out of mlr 6.24.0.

## Context

Found by BL-617. Interpolating a percentile between two maps or arrays gives absent, and the verb puts it in the record. Measured with the records `{"x":[1,2]}`, `{"x":{"b":3}}`, `{"x":[]}`, `{"x":{}}`, `{"x":5}`, `{"x":null}`, `{"x":true}`, `{"x":"abc"}` as JSON input and `stats1 -i -a p50 -f x` or `--seed 1 bootstrap-ci -i -f x -n 20 -a p50`:

- DKVP, XTAB and CSV output: mlr writes `(absent)`, snip an empty value.
- JSON output: mlr writes `mlr: internal coding error: absent-values should not have been assigned` and `mlr: exiting due to data error` on standard error, `[` on standard output, and exits 1. snip writes `"x_p50": ,`, which is not JSON, and exits 0.

## Acceptance criteria

- [ ] A differential test runs both verbs above with DKVP, XTAB, CSV and JSON output, and matches mlr 6.24.0.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
