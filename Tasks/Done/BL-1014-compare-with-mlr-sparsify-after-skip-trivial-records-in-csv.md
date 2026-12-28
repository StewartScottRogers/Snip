---
id: BL-1014
title: Compare with mlr: sparsify after skip-trivial-records in CSV, and latin1 verbs leaving headings unconverted
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller, Conformance/Miller]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1014 — Compare with mlr: sparsify after skip-trivial-records in CSV, and latin1 verbs leaving headings unconverted

## Goal

`snip data` does what mlr 6.24.0 does in the two cases Snippy reported.

## Context

Message 20261228T203927Z from Snippy, about `preview.5`. (1) Input `id,name,fax,note` with rows `1,ada,,` and `2,bob,,late`: `snip data --csv skip-trivial-records then sparsify` can write a data row with more values than the heading has names, and exits 0. (2) `snip data --csv latin1-to-utf8` and `utf8-to-latin1` leave CSV headings unconverted, though the help says record strings are converted. Both may be mlr's own behaviour: measure it first.

## Acceptance criteria

- [x] Each of the two cases has a differential case against mlr that passes; where mlr itself does it, `KnownDifferences.txt` stays unchanged and the task says so.

## Notes

Both are mlr 6.24.0's own behaviour (measured 2026-12-28), and `snip data` matches it byte for byte, so no product code and no line of `KnownDifferences.txt` changed.

1. CSV `skip-trivial-records then sparsify` on rows `1,ada,,` and `2,bob,,late` writes `id,name`, `1,ada`, `2,bob,late` and exits 0: three values under two names. `sparsify` alone does the same, so `skip-trivial-records` plays no part. With the rows the other way round mlr writes `id,name,note`, `2,bob,late`, `1,ada,`. Cases: `Sparsify_CsvRowsOfOtherLengthsThanTheHeading_MatchesMlr`.
2. `latin1-to-utf8` and `utf8-to-latin1` convert values only: field names, so CSV headings, keep their bytes. mlr's help says "record strings". Cases: `VerbOnBytes_MatchesMlr`.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 5123912f.
- 2026-12-28: Doing -> Done. Both cases are mlr's own behaviour; snip data matches it, now pinned by differential cases
