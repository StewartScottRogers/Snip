---
id: BL-984
title: Compare mlr's join of a left file that ends in an error without depending on mlr's race
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerJsonInputErrorDifferentialTests.cs]
requirement: none
created: 2026-12-27
completed:
---
# BL-984 — Compare mlr's join of a left file that ends in an error without depending on mlr's race

## Goal

The differential test of a join whose left file ends in an error passes or fails only on what snip and mlr do, not on mlr's race.

## Context

Integration run 52085883646 at 01e831ec, Linux: `Data_JoinsLeftFileEndsInAnError_MatchesMlr` (the row with `join -s`) failed once, `stdout: upstream 2 bytes, snip 2 bytes, first difference at byte 0`, probably the `end{print NR}` count. It passed at df1094e7 with the same code. mlr's answer may vary between runs, as in BL-974: measure it many times before changing the test or snip.

## Acceptance criteria

- [ ] The Notes give how often the pinned mlr printed each answer, and the test passes 100 times in a row on Linux while a planted fault in snip still fails it.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 17f62814.
