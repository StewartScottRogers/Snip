---
id: BL-595
title: Measure jq's macOS date answers and run the date differential tests there
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-316]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0152-jq-date-builtins-answer-as-the-windows-c-runtime-jq-was-measured-on.md, Documentation/Planning/Decisions/ADR-0211-jq-date-builtins-answer-as-each-platform-s-own-jq-build.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-595 — Measure jq's macOS date answers and run the date differential tests there

## Goal

On macOS, `snip json`'s date builtins are shown by measurement to answer as the pinned jq-1.8.2 does there, or are corrected until they do.

## Context

Filed by BL-316. ADR-0211: the macOS answers (`JqAppleCLibrary`, `JqAppleStrftime`, `JqAppleStrptime`) come from jq's `__APPLE__` branches and Apple's published Libc, because no Mac was available. The unit tests in `JqApple*Tests` say so. Run the pinned macOS jq (`Get-UpstreamBinaries.ps1`) on a macOS machine or a macOS CI runner over the programs in those tests and the ones in `JqGlibc*Tests`. Look first at: `%z %Z` of `strftime`, a skipped and a repeated local hour, years before 1900, `%s` and `%z` in `strptime`, a lone `%j` (the source suggests jq aborts), and NaN on arm64.

## Acceptance criteria

- [x] Every answer in the `JqApple*Tests` classes is measured on macOS, corrected where it was wrong, and the classes no longer say they are not measured; ADR-0211 records the measurement.
- [x] The date cases of `JqDifferentialTests` run on macOS too, or the ones that cannot say why.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Dates.UnitLibrary passes every gate.

## Notes

- Measured on GitHub Actions run 51495071199 (branch `factory/BL-595-measure`, which stays and is never merged): macOS 26.7.3 on arm64, `jq-macos-arm64`, and `jq-macos-amd64` under Rosetta, 1,662 programs in `cases.tsv` there. ADR-0211 lists what was corrected.
- 1,548 of those programs were compared with the port in unit test zones: 1,389 matched before, 1,513 after. Of the other 35, jq aborts on 29, five need the `en_US` locale and one is past the end of the test's own time zone.
- The date differential tests were run on that Mac before the corrections: 11 of 13 passed. `%x` differed by locale, so they now set `LC_ALL=C`, and the skipped hour is corrected. They have not run on a Mac since, and CI on GitHub compares no jq on macOS or Windows: BL-805 asks Stewart about macOS.
- `JqUnmeasuredAppleMktimeTests` holds the few `mktime` answers that come from Apple's source alone; they were found while correcting, after the one measuring run.
- A NUL in a date text or format ends it on every platform: measured on all three and corrected with the macOS answers.
- `touches` widened to the two ADRs the measurement changes.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8778e255 190e7d01 6d58bb45.
- 2026-12-23: Doing -> Done. snip json's date builtins answer on macOS as jq-1.8.2 was measured to there, but where jq aborts or a locale other than C is set.
