---
id: BL-987
title: Compare three faults Snippy reports in snip data: put --seed, typeof a JSON null, and --files with CRLF lines
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller, Conformance/Miller]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-987 — Compare three faults Snippy reports in snip data: put --seed, typeof a JSON null, and --files with CRLF lines

## Goal

snip data does what mlr does for all three cases.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.2 on Windows, writing recipes, and compared none of it with the upstream: measure the pinned program first, on current code. Where snip copies the upstream, keep it and say so in the Notes. 2: `put --seed 7 '$r=urand()'` exited 0 with different numbers each run. 4: `put '$t=typeof($a)'` on `{"a":null}` from JSON gave `string`, and is_not_empty passed it. 5: `--files list.txt` with CRLF line endings could not open the file.

## Acceptance criteria

- [x] The Notes give what mlr does for each, on Windows for the CRLF list too, a differential case covers each, and snip matches.

## Notes

Measured with the pinned mlr 6.24.0 on Windows; the differential cases ran live on Windows and Linux. mlr does the same as
current snip in all three, so no code under `Original/Miller` changed.

- `put --seed 7 '$r=urand()'`: mlr also exits 0 with different numbers each run. `put` and `filter` take a main flag after
  the verb, and `--seed` there is checked (`abc` or no value is an error) but changes no draw. `mlr --seed 7 put ...`,
  before the verb, is the one that repeats. Kept.
- `typeof` of a JSON null: mlr gives `null`; `is_not_empty` is true, `is_not_null` false. snip gives the same. 0.1.0-preview.2
  read a JSON null as the string `null`, which 17793ad3 fixed; preview.3 and preview.4 hold the fix.
- `--files` with CRLF lines: mlr on Windows keeps the carriage return in the name and fails with `mlr: open a.dkvp<CR>: The
  filename, directory name, or volume label syntax is incorrect.`, exit 1; a last line with no newline is not read. Kept.
- Cases: `Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSnippyReportDifferentialTests.cs`, 14 passed on
  Windows and 14 on Linux.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: ff7e07bc.
- 2026-12-27: Doing -> Done. snip data already does what mlr does in all three reported cases; differential cases cover each
