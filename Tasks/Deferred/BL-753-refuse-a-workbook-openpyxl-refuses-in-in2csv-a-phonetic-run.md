---
id: BL-753
title: Refuse a workbook openpyxl refuses in in2csv: a phonetic run without its bounds, styles without fonts
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Excel, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Excel]
requirement: none
created: 2026-12-23
completed:
---
# BL-753 — Refuse a workbook openpyxl refuses in in2csv: a phonetic run without its bounds, styles without fonts

## Goal

`snip csv in2csv` ends with the exception openpyxl 3.1.5 raises for these two damaged workbooks, instead of converting them.

## Context

Found in BL-510 when the real in2csv was given the unit tests' `XlsxFixture` workbook. Its shared string with `<rPh>` that has no `sb` and `eb` ends in `TypeError: expected <class 'int'>`. With that taken out, its styles, a `cellStyleXfs` and `cellStyles` but no `fonts`, end in `IndexError: list index out of range`. snip converts both. BL-610 made the fixture a workbook openpyxl reads, and found that an empty `<fill/>` ends in `TypeError: expected <class 'openpyxl.styles.fills.Fill'>`. `KnownDifferences.txt` lists all three: take its line out here.

## Acceptance criteria

- [ ] Unit tests pin the standard error and exit code 1 for both workbooks.
- [ ] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
