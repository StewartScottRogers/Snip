---
id: BL-1009
title: Make the two Miller differential rows that failed on Linux pass: seqgen then head, and --files
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller, Conformance/Miller]
requirement: none
created: 2026-12-28
completed:
---
# BL-1009 — Make the two Miller differential rows that failed on Linux pass: seqgen then head, and --files

## Goal

The two Miller comparisons that failed on the Linux integration runner pass.

## Context

Job 161749626250 of run 52301608045 (commit 5a5b3551) is green but `Run_SeqgenAroundHead_MatchesMlr` (seqgen then head -n 0 then put end) and `Run_FilesList_MatchesMlr` (CRLF file list) each fail a row. Read the log.

## Acceptance criteria

- [ ] Both rows pass in the Linux Integration job, or a measured variation of mlr itself is recorded and the row compares what mlr fixes.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: bc7974ad.
