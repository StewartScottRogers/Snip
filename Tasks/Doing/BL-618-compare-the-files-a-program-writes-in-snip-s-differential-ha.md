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
completed:
---
# BL-618 — Compare the files a program writes in Snip's differential harness

## Goal

A differential test can require that `snip` leaves the same files, with the same bytes, as the upstream.

## Context

See ADR-0233. `DifferentialHarness` runs both programs in fresh copies of one fixture and compares exit code, standard output and standard error, then deletes each tree. Miller's `tee` and `split` write their results to files, so nothing they do would be compared. Add an option on `DifferentialCase` that also compares the tree each program leaves: relative paths and contents, not times. `MillerComparer` gets a method that turns it on. Existing cases keep their behaviour.

## Acceptance criteria

- [ ] Unit tests with a fake runner show a difference report for a missing file, an extra file, a missing folder and different bytes, each naming the path, and none for equal trees.
- [ ] With the option off, a case whose programs write different files still matches.
- [ ] `MillerComparer` has a method that compares written files, and the class `MillerRunsAndErrorsDifferentialTests` still passes unchanged.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Conformance.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c1addb39 964f989a 758fca91 cca54565.
