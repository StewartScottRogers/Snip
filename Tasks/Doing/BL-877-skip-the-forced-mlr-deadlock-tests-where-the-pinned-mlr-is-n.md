---
id: BL-877
title: Skip the forced mlr deadlock tests where the pinned mlr is not installed
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHeadDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-877 — Skip the forced mlr deadlock tests where the pinned mlr is not installed

## Goal

The tests that BL-859 added to `MillerHeadDifferentialTests` end Inconclusive, as every other comparison does, where the pinned mlr is not installed.

## Context

In Integration run 51583318161 (05b3c0d2, windows-latest, which has no mlr) three tests of the Miller project failed. `Run_TwoHeadsAndMlrAlwaysDeadlocks_FailsAndSaysMlrGaveNoAnswer` and `Run_TwoHeadsAndSnipDiffersAfterMlrDeadlocked_Fails` expect an `AssertFailedException` and get the `AssertInconclusiveException` of the missing mlr. The third is probably `Run_TwoHeadsAndOnlySnipDeadlocks_FailsWithoutARepeat`, written the same way; its name is torn apart in the log. macOS has no mlr either.

## Acceptance criteria

- [ ] Without `SNIP_UPSTREAM_MILLER` the whole Miller Integration project has no failed test on Windows, and these tests are skipped with the usual message.
- [ ] With the pinned mlr they run and pass on Windows and on Linux.
- [ ] No other test under `Conformance` expects a failure in a way that a missing upstream breaks; Notes say how that was checked.

## Notes
## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 129e53ac 56565ed3 c5cd81b8.
