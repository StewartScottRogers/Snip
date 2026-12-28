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
completed:
---
# BL-1014 — Compare with mlr: sparsify after skip-trivial-records in CSV, and latin1 verbs leaving headings unconverted

## Goal

`snip data` does what mlr 6.24.0 does in the two cases Snippy reported.

## Context

Message 20261228T203927Z from Snippy, about `preview.5`. (1) Input `id,name,fax,note` with rows `1,ada,,` and `2,bob,,late`: `snip data --csv skip-trivial-records then sparsify` can write a data row with more values than the heading has names, and exits 0. (2) `snip data --csv latin1-to-utf8` and `utf8-to-latin1` leave CSV headings unconverted, though the help says record strings are converted. Both may be mlr's own behaviour: measure it first.

## Acceptance criteria

- [ ] Each of the two cases has a differential case against mlr that passes; where mlr itself does it, `KnownDifferences.txt` stays unchanged and the task says so.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 5123912f.
