---
id: BL-720
title: Write an absent field as mlr does in snip data's output
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-720 — Write an absent field as mlr does in snip data's output

## Goal

A field whose value is absent comes out of `snip data` as out of mlr 6.24.0.

## Context

Found by BL-617. Interpolating a percentile between two maps or arrays gives absent, and the verb puts it in the record. Measured with the records `{"x":[1,2]}`, `{"x":{"b":3}}`, `{"x":[]}`, `{"x":{}}`, `{"x":5}`, `{"x":null}`, `{"x":true}`, `{"x":"abc"}` as JSON input and `stats1 -i -a p50 -f x` or `--seed 1 bootstrap-ci -i -f x -n 20 -a p50`:

- DKVP, XTAB and CSV output: mlr writes `(absent)`, snip an empty value.
- JSON output: mlr writes `mlr: internal coding error: absent-values should not have been assigned` and `mlr: exiting due to data error` on standard error, `[` on standard output, and exits 1. snip writes `"x_p50": ,`, which is not JSON, and exits 0.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- BL-688 measured an absent in an array: `mlr -n --ojsonl put 'end{emit1 {"a":[@n]}}'` ends with the error above and exit code 1, where snip writes `{"a": []}` and exits 0; followed by `then json-stringify`, mlr writes `{"a": "(error)"}`. With `--oxtab --no-auto-flatten` mlr writes only the first line of the error and exits 1, where snip writes `a (error)`. With `--jvquoteall` both write `"(absent)"` since BL-688.

Closed by BL-928 without building it, by the rule of ADR-0395: only a percentile between maps, or a variable never set inside an array, shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test runs both verbs above with DKVP, XTAB, CSV and JSON output, and matches mlr 6.24.0.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a percentile between maps, or a variable never set inside an array, shows it.
