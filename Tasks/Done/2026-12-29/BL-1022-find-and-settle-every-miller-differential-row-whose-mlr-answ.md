---
id: BL-1022
title: Find and settle every Miller differential row whose mlr answer depends on timing
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-29
completed: 2026-12-29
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

- [x] The rows that can answer in more than one way are found by running the class repeatedly against the pinned mlr under load, not only by reading, and listed in the task.
- [x] Each is settled without skipping it, and the whole Miller class passes 20 runs in a row on Linux.

## Notes

`touches` was widened to the ADR folder and `KnownDifferences.txt` (a shared list); no other task was in Doing.

How they were found (Linux container, pinned mlr 6.24.0): every mlr command line of one run of the class was recorded with its input and files (5,474
distinct), and each was replayed on 1, 2, 4 and 22 processors with 24 workers at once, up to 150 times, then those that fail up to 1,000 times, each
pass also bounded by seconds for each command line, so slow ones ran fewer times.

Rows mlr answers in more than one way, and how each is settled:

| Row | Settled by |
|---|---|
| Recutils, two bad lines, batches of 2 | new: ADR-0586, `BrokenInput_TwoBadLines_ReportsTheLaterAsMlrNearlyAlwaysDoes` |
| Long output, assertion loses the batch (3 rows) | new: ADR-0586, `Run_AssertionAfterLongOutput_LosesItAsMlrNearlyAlwaysDoes` |
| Wrong row then quote | ADR-0585, now through the same mechanism |
| `seqgen` then `head -n 0` / `-n 2`; `--files` with two missing files | ADR-0576 (one processor) |
| Two `head`s: deadlock | `AssertMatchesRepeatingMlrDeadlocksAsync` |
| `--prepipe` then `head`: smaller count | `AssertBothCountEveryRecordAsync` (ADR-0451) |

Vary, with no effect on a comparison: `--time` output and the temporary name of a failed `-I` (the tests allow for both), the file a `tee` had written
before an assertion (that test does not compare files). Damaged `.zst` files answer differently on one processor than on several, the same in every
run on each: a line in `KnownDifferences.txt`. Endless standard input was cut to 2,000,000 bytes for the replay.

The 20 runs: four containers of four processors each ran the whole class five times beside one another, 20 passes and no failure (3,305 passed,
119 skipped each).

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: f33b5d5f d50c22d3.
- 2026-12-29: Doing -> Done. Two more rows settled by one mechanism (ADR-0586); the Miller class passed 20 runs on Linux.
