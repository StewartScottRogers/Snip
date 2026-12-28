---
id: BL-984
title: Compare mlr's join of a left file that ends in an error without depending on mlr's race
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerJsonInputErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-984 — Compare mlr's join of a left file that ends in an error without depending on mlr's race

## Goal

The differential test of a join whose left file ends in an error passes or fails only on what snip and mlr do, not on mlr's race.

## Context

Integration run 52085883646 at 01e831ec, Linux: `Data_JoinsLeftFileEndsInAnError_MatchesMlr` (the row with `join -s`) failed once, `stdout: upstream 2 bytes, snip 2 bytes, first difference at byte 0`, probably the `end{print NR}` count. It passed at df1094e7 with the same code. mlr's answer may vary between runs, as in BL-974: measure it many times before changing the test or snip.

## Acceptance criteria

- [x] The Notes give how often the pinned mlr printed each answer, and the test passes 100 times in a row on Linux while a planted fault in snip still fails it.

## Notes

Cause: mlr 6.24.0 itself differs from run to run under `join -s`, in how many main input records it has counted in `NR` when the left
file's error ends it. mlr Linux x64 on the test's files, stdout of `end{print NR}` (exit 1 and the same stderr in every run):

| join | processors | printed 1 | printed 2 |
|---|---|---|---|
| without `-s` | 22, 4, 1 | 4000 runs of 4000 | 0 |
| `-s` | 22 | 749 | 251 |
| `-s` | 4 | 1454 | 546 |
| `-s` | 1 | 751 | 249 |

With a main input of one record (`a,c` / `4,y`) `join -s` printed 1 in 5000 runs of 5000 (22, 4 and 1 processors). snip printed 1 in
500 runs of 500 on the two-record file, so snip is not changed. The `-s` row now reads that one-record file; the comparison stays byte
for byte. One line in `KnownDifferences.txt` notes the difference.

Linux: both join rows passed in 100 runs of 100; the class (11 tests) passed once. With snip's sorted join made to read the whole left
file before the first record, the `-s` row failed. Windows: the class passed 11 of 11, once. No unit library changed, so there is no
coverage to measure.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 17f62814.
- 2026-12-27: Doing -> Done. mlr itself differs under join -s; the row now reads a one-record main input and passed 100 of 100 on Linux
