---
id: BL-420
title: snip data rejects a multi-character CSV comment prefix as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-420 — snip data rejects a multi-character CSV comment prefix as mlr 6.24.0 does

## Goal

--icsv --pass-comments-with // (or --skip-comments-with //) fails with mlr's message.

## Context

Measured in BL-176: mlr --icsv --pass-comments-with '//' --ojson cat sl.csv exits 1 with 'mlr: for CSV, the comment prefix must be a single character'. snip data passes the comment and writes the record. The CSV reader should throw MillerFormatException when it is made, as the CSV writer does for OFS.

## Acceptance criteria

- [x] The measured command line gives mlr 6.24.0's stderr and exit 1, pinned by a unit test in Snip.Miller.Formats.UnitTests.
- [x] Measure TSV and CSV-lite with the same flag, and pin whatever mlr gives.

## Notes

- `CsvRecordReader` refuses the prefix when it is made. mlr counts bytes, so an empty prefix and `é` fail too; its IFS and IRS errors come first. The refusal also comes before a missing file and with `-n`, on both sides.
- TSV, CSV-lite and TSV-lite accept `//` (pass writes the line, skip drops it); pinned for TSV and CSV-lite.
- Git Bash turns the argument `//` into `/`: set `MSYS2_ARG_CONV_EXCL='*'` when measuring.
- Differences found outside these touches are filed: BL-577 (empty prefix), BL-578 (non-ASCII IFS and OFS), BL-579 (DSL parse error order).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: ed03fb8d a3722454.
- 2026-12-22: Doing -> Done. snip data --icsv refuses a comment prefix that is not one byte with mlr 6.24.0's message; TSV and CSV-lite accept it, pinned by tests
