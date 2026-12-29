---
id: BL-1021
title: Make the Miller differential row wrongthenquote.csv stop failing when mlr reports the other of its two errors
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller]
requirement: none
created: 2026-12-29
completed:
---
# BL-1021 — Make the Miller differential row wrongthenquote.csv stop failing when mlr reports the other of its two errors

## Goal

The Linux integration job no longer fails on this row when mlr's answer changes from run to run.

## Context

Integration run 52554021999 (commit 21e08491), Linux: `Data_QuoteThatDoesNotParse_MatchesMlr ("wrongthenquote.csv")` failed. mlr
reported the wrong row length of row 2 where the test, and snip, give the quote error of line 4. The same row passed in run
52530760372 (commit 8d15db85), and no Miller file differs between the two. See ADR-0576 for how two other Miller comparisons with
the same kind of race were settled. It keeps a merge to `master` waiting.

## Acceptance criteria

- [ ] Which answers mlr 's pinned release gives for this file, and on what it depends, is measured and written in the test or an ADR.
- [ ] The comparison passes against the pinned mlr in 20 runs in a row on Linux.

## Notes

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: b9ca6d5b 0ea7f7f6.
