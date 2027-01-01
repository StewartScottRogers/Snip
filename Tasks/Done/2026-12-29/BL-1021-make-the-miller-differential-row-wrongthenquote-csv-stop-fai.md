---
id: BL-1021
title: Make the Miller differential row wrongthenquote.csv stop failing when mlr reports the other of its two errors
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller, Documentation/Planning/Decisions/ADR-0585-a-run-of-mlr-that-reports-the-quote-before-the-wrong-row-is-repeated.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1021 — Make the Miller differential row wrongthenquote.csv stop failing when mlr reports the other of its two errors

## Goal

The Linux integration job no longer fails on this row when mlr's answer changes from run to run.

## Context

Integration run 52554021999 (commit 21e08491), Linux: `Data_QuoteThatDoesNotParse_MatchesMlr ("wrongthenquote.csv")` failed. mlr
reported the quote error of line 4 where snip gives the wrong row length of row 2. The same row passed in run
52530760372 (commit 8d15db85), and no Miller file differs between the two. See ADR-0576 for how two other Miller comparisons with
the same kind of race were settled. It keeps a merge to `master` waiting.

## Acceptance criteria

- [x] Which answers mlr 's pinned release gives for this file, and on what it depends, is measured and written in the test or an ADR.
- [x] The comparison passes against the pinned mlr in 20 runs in a row on Linux.

## Notes

- The Context as filed had the two answers the wrong way round; it is corrected from the job's log. The row length is what mlr nearly always gives
  (ADR-0455), so snip was right.
- ADR-0585 has the measurement. A run of mlr that reports the quote is repeated; running mlr on one processor was not enough on a busy one.
- 20 runs in a row on Linux were in a container of the `snip-upstream-tests` image limited to 4 processors: 20 of 20 passed, and the class passed 22 of 22.
  On Windows, 60 runs on 4 processors passed, and mlr was repeated for the quote in 4 of them.
- `touches` was widened by ADR-0585 and the ADR index.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: b9ca6d5b 0ea7f7f6.
- 2026-12-29: Doing -> Done. mlr now and then reports the quote; that run is repeated and snip's answer stays pinned (ADR-0585).
