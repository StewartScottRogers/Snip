---
id: BL-587
title: Stop mlr expanding the lone star in SeparatorRegexErrorDifferentialTests on Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/SeparatorRegexErrorDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-587 — Stop mlr expanding the lone star in SeparatorRegexErrorDifferentialTests on Windows

## Goal

`BadPattern_WritesGoMessageAndExitsOne_MatchesMlr ("--ifs-regex","*")` compares the bad pattern's message on Windows as elsewhere.

## Context

Found by BL-501, whose change does not reach it. With the pinned mlr 6.24.0 on Windows the test fails every time: mlr appears to expand the lone `*` to the files of the fixture directory, so it answers `mlr: verb "gaps.csv" not found.` where snip answers with the regex error. Measure first whether that expansion is mlr's own; if it is, decide whether `snip data` should do the same.

## Acceptance criteria

- [ ] What the pinned mlr does with an argument `*` on Windows is measured and written in the test or in Miller.md.
- [ ] SeparatorRegexErrorDifferentialTests passes on Windows with the pinned mlr, without dropping the case elsewhere.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 68425eab 9f7b57a4.
