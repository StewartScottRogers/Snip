---
id: BL-1022
title: Find and settle every Miller differential row whose mlr answer depends on timing
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller]
requirement: none
created: 2026-12-29
completed:
---
# BL-1022 — Find and settle every Miller differential row whose mlr answer depends on timing

## Goal

The Linux integration job stops failing, one row at a time, on Miller comparisons whose answer changes from run to run.

## Context

Integration run 52566569407 (commit 78f72cbc), Linux: `BrokenInput_MatchesMlr` for `--irecutils --ojson --records-per-batch 2 cat`
with two broken lines failed: mlr reported `bad`, snip and the test `worse`. BL-1021 (ADR-0585), BL-1009 and ADR-0576 each settled
single rows of the same kind. Look through the whole Miller comparison class for inputs where mlr's goroutines can answer in more
than one way (two errors, an error beside output or an early exit such as head) and settle them together.

## Acceptance criteria

- [ ] The rows that can answer in more than one way are found by running the class repeatedly against the pinned mlr under load, not only by reading, and listed in the task.
- [ ] Each is settled without skipping it, and the whole Miller class passes 20 runs in a row on Linux.

## Notes

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: f33b5d5f d50c22d3.
