---
id: BL-1009
title: Make the two Miller differential rows that failed on Linux pass: seqgen then head, and --files
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller, Conformance/Miller, Documentation/Planning/Decisions/ADR-0576-two-miller-comparisons-run-mlr-on-one-processor-where-its-answer-is-fixed.md]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1009 — Make the two Miller differential rows that failed on Linux pass: seqgen then head, and --files

## Goal

The two Miller comparisons that failed on the Linux integration runner pass.

## Context

Job 161749626250 of run 52301608045 (commit 5a5b3551) is green but `Run_SeqgenAroundHead_MatchesMlr` (seqgen then head -n 0 then put end) and `Run_FilesList_MatchesMlr` (CRLF file list) each fail a row. Read the log.

## Acceptance criteria

- [x] Both rows pass in the Linux Integration job, or a measured variation of mlr itself is recorded and the row compares what mlr fixes.

## Notes

- Both failures are faults of the test, not of snip: mlr 6.24.0 itself varies with the processors it has (ADR-0576, with the counts).
  `seqgen ... head -n 0` gave 1000 or 1500; `--files` with two files that do not open named either one. The `head -n 2` row varied too.
- The two tests run mlr on one processor and repeat its rare other `seqgen` count; snip is still compared byte for byte. `Original/Miller` is unchanged.
- Checked: the rows with the pinned mlr in Linux containers and on Windows. The Linux Integration job itself has not run this commit.
  The second half of the criterion is what was met.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: bc7974ad.
- 2026-12-28: Doing -> Done. Test fault: mlr varies with its processors; the two comparisons run it on one (ADR-0576).
