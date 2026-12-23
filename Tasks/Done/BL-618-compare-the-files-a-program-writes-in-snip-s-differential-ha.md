---
id: BL-618
title: Compare the files a program writes in Snip's differential harness
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-422]
touches: [Conformance/Harness/Snip.Conformance.UnitLibrary, Conformance/Harness/Snip.Conformance.UnitTests/DifferentialHarnessTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/WrittenFilesTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-618 — Compare the files a program writes in Snip's differential harness

## Goal

A differential test can require that `snip` leaves the same files, with the same bytes, as the upstream.

## Context

See ADR-0233. `DifferentialHarness` runs both programs in fresh copies of one fixture and compares exit code, standard output and standard error, then deletes each tree. Miller's `tee` and `split` write their results to files, so nothing they do would be compared. Add an option on `DifferentialCase` that also compares the tree each program leaves: relative paths and contents, not times. `MillerComparer` gets a method that turns it on. Existing cases keep their behaviour.

## Acceptance criteria

- [x] Unit tests with a fake runner show a difference report for a missing file, an extra file, a missing folder and different bytes, each naming the path, and none for equal trees.
- [x] With the option off, a case whose programs write different files still matches.
- [x] `MillerComparer` has a method that compares written files, and the class `MillerRunsAndErrorsDifferentialTests` still passes unchanged.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Conformance.UnitLibrary passes every gate.

## Notes

- `DifferentialCase.ComparesWrittenFiles` (off by default) turns it on; `MillerComparer.AssertMatchesWithWrittenFilesAsync` uses it.
- A symbolic link is compared by its target and never followed. A report describes at most 10 paths, 20 lines a side and 200 characters a line.
- Checked with a temporary test against mlr 6.24.0: the DSL `tee > $color.".json", $*` matches, files included; the verb `tee`, not ported yet, is reported with `file out.json: missing from snip's tree`.
- The Miller (243) and fd (37) differential tests gave the same result per test before and after. One Miller test failed both times: the lone star of BL-587.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c1addb39 964f989a 758fca91 cca54565.
- 2026-12-23: Doing -> Done. A differential case can also compare the files each program leaves, by path and bytes
