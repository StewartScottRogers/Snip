---
id: BL-608
title: Read xls files of Excel 2 to 4 (BIFF2 to BIFF4) in in2csv
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-304]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-608 — Read xls files of Excel 2 to 4 (BIFF2 to BIFF4) in in2csv

## Goal

in2csv converts xls files of BIFF2, BIFF3, BIFF4 and BIFF4W as csvkit 2.2.0 does through xlrd 2.0.2, in place of `NotImplementedError: snip csv cannot read xls files from before Excel 5.0 yet`.

## Context

Left out of BL-304 for size (ADR-0223). Those files are a bare BIFF stream, with their own cell records (row, column and three attribute bytes), one-byte string lengths, the `IXFE` record, and BIFF4W's `SHEETSOFFSET` and `SHEETHDR`. xlrd also prints `*** WARNING: on_demand is not supported for this Excel version.` and a second line to standard output. xlrd is in the container of ADR-0195 and its licence is recorded.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: refused with a message, and Excel 4 is from 1992. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests convert hand-built BIFF2, BIFF3, BIFF4 and BIFF4W files, with output measured from the real in2csv.
- The new records are bounded as ADR-0223 asks, with tests on damaged files.
- Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): refused with a message, and Excel 4 is from 1992.
