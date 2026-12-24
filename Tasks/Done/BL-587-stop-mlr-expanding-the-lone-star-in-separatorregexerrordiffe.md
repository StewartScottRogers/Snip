---
id: BL-587
title: Stop mlr expanding the lone star in SeparatorRegexErrorDifferentialTests on Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/SeparatorRegexErrorDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-587 — Stop mlr expanding the lone star in SeparatorRegexErrorDifferentialTests on Windows

## Goal

`BadPattern_WritesGoMessageAndExitsOne_MatchesMlr ("--ifs-regex","*")` compares the bad pattern's message on Windows as elsewhere.

## Context

Found by BL-501, whose change does not reach it. With the pinned mlr 6.24.0 on Windows the test fails every time: mlr appears to expand the lone `*` to the files of the fixture directory, so it answers `mlr: verb "gaps.csv" not found.` where snip answers with the regex error. Measure first whether that expansion is mlr's own; if it is, decide whether `snip data` should do the same.

## Acceptance criteria

- [x] What the pinned mlr does with an argument `*` on Windows is measured and written in the test or in Miller.md.
- [x] SeparatorRegexErrorDifferentialTests passes on Windows with the pinned mlr, without dropping the case elsewhere.

## Notes

- Measured with the pinned mlr 6.24.0 on Windows, started by `ProcessStartInfo.ArgumentList` with no shell, `MSYSTEM` unset, empty and `UCRT64`. mlr itself expands: jq started the same way got `*`, `?` and `[ab]*` unchanged, mlr stops expanding when `MSYSTEM` is not empty, and its source at the tag does it (`GetArgs` in `pkg/platform/getargs_windows.go`: `filepath.Glob` on every argument). The cases are listed in BL-758.
- The test sets `MSYSTEM` for both programs, so mlr leaves the pattern alone whatever files the directory holds. All 16 cases stay on every system.
- `touches` widened to `MillerComparer.cs`, which no task in Doing names: the comparison with a case's own environment needed a method there.
- Other Miller differential tests: before the change the whole project ran with `MSYSTEM` unset (1774 passed, 2 skipped, only this `*` case failed) and with `UCRT64` (1775 passed, 2 skipped). Of the 2354 mlr command lines logged in the first run, only this one held an argument that matched a fixture file.
- Once BL-758 is done this test needs no change: with `MSYSTEM` set neither program should expand. BL-758 adds its own cases with `MSYSTEM` unset.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 68425eab 9f7b57a4.
- 2026-12-23: Doing -> Done. The bad-pattern test compares every pattern's message on Windows whatever files its directory holds; mlr itself expands wildcards there.
