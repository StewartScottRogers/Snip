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
completed:
---
# BL-987 — Compare three faults Snippy reports in snip data: put --seed, typeof a JSON null, and --files with CRLF lines

## Goal

snip data does what mlr does for all three cases.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.2 on Windows, writing recipes, and compared none of it with the upstream: measure the pinned program first, on current code. Where snip copies the upstream, keep it and say so in the Notes. 2: `put --seed 7 '$r=urand()'` exited 0 with different numbers each run. 4: `put '$t=typeof($a)'` on `{"a":null}` from JSON gave `string`, and is_not_empty passed it. 5: `--files list.txt` with CRLF line endings could not open the file.

## Acceptance criteria

- [ ] The Notes give what mlr does for each, on Windows for the CRLF list too, a differential case covers each, and snip matches.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: ff7e07bc.
