---
id: BL-1002
title: Fix flaky CI test Search_NamesOfAnyBytes --pre on Linux
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepNameBytesDifferentialTests.cs]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-1002 — Fix flaky CI test Search_NamesOfAnyBytes --pre on Linux

## Goal

`Search_NamesOfAnyBytes_MatchesRg` with `--pre "./run$F" --sort path . d` passes on every run on Linux.

## Context

Found while testing BL-998: in a Linux container the case failed 4 of 5 runs on the unchanged base (commit 77fb2261) and 4 of 5 with BL-998. rg's and snip's sets of `.gz` lines differ from run to run: the preprocessor writes `ran` before it writes the file, so whether the NUL is in the first read, and with it whether the match and a warning or nothing is printed, depends on timing.

## Acceptance criteria

- [x] The case passes 20 runs in a row on Linux, and still compares a name that is not UTF-8 through `--pre`.

## Notes

- Cause: a fault of the test, not of BL-998 or of snip. `run$F` wrote `ran` (`echo`), then the file (`cat`). Both rg and snip
  stop a walked file at the first buffer that holds a NUL byte, so a `.gz` file printed `ran` and a warning when the two writes
  were read apart, and nothing when they were read together.
- Fix: `run$F` puts 64 KiB of empty lines, which `.` does not match, between the two, so the NUL is never in the first buffer.
  Both `.gz` names now always print `ran` and the warning; before, that was compared only when the timing allowed it.
- Measured in a Linux container with rg 16.0.0: before, 0 of 20 passed; after, 40 of 40, and the class's 43 tests five times over.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8f64b608.
- 2026-12-27: Doing -> Done. The --pre name-bytes case no longer depends on pipe timing: 40 of 40 runs passed on Linux.
