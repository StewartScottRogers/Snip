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
completed:
---
# BL-1002 — Fix flaky CI test Search_NamesOfAnyBytes --pre on Linux

## Goal

`Search_NamesOfAnyBytes_MatchesRg` with `--pre "./run$F" --sort path . d` passes on every run on Linux.

## Context

Found while testing BL-998: in a Linux container the case failed 4 of 5 runs on the unchanged base (commit 77fb2261) and 4 of 5 with BL-998. rg's and snip's sets of `.gz` lines differ from run to run: the preprocessor writes `ran` before it writes the file, so whether the NUL is in the first read, and with it whether the match and a warning or nothing is printed, depends on timing.

## Acceptance criteria

- [ ] The case passes 20 runs in a row on Linux, and still compares a name that is not UTF-8 through `--pre`.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8f64b608.
