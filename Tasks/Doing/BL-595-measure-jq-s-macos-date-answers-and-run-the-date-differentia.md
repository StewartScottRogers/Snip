---
id: BL-595
title: Measure jq's macOS date answers and run the date differential tests there
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-316]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-595 — Measure jq's macOS date answers and run the date differential tests there

## Goal

On macOS, `snip json`'s date builtins are shown by measurement to answer as the pinned jq-1.8.2 does there, or are corrected until they do.

## Context

Filed by BL-316. ADR-0211: the macOS answers (`JqAppleCLibrary`, `JqAppleStrftime`, `JqAppleStrptime`) come from jq's `__APPLE__` branches and Apple's published Libc, because no Mac was available. The unit tests in `JqApple*Tests` say so. Run the pinned macOS jq (`Get-UpstreamBinaries.ps1`) on a macOS machine or a macOS CI runner over the programs in those tests and the ones in `JqGlibc*Tests`. Look first at: `%z %Z` of `strftime`, a skipped and a repeated local hour, years before 1900, `%s` and `%z` in `strptime`, a lone `%j` (the source suggests jq aborts), and NaN on arm64.

## Acceptance criteria

- [ ] Every answer in the `JqApple*Tests` classes is measured on macOS, corrected where it was wrong, and the classes no longer say they are not measured; ADR-0211 records the measurement.
- [ ] The date cases of `JqDifferentialTests` run on macOS too, or the ones that cannot say why.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Dates.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8778e255 190e7d01 6d58bb45.
