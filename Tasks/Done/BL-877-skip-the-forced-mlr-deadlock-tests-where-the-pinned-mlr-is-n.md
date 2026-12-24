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
completed: 2026-12-24
---
# BL-877 — Skip the forced mlr deadlock tests where the pinned mlr is not installed

## Goal

The tests that BL-859 added to `MillerHeadDifferentialTests` end Inconclusive, as every other comparison does, where the pinned mlr is not installed.

## Context

In Integration run 51583318161 (05b3c0d2, windows-latest, which has no mlr) three tests of the Miller project failed. `Run_TwoHeadsAndMlrAlwaysDeadlocks_FailsAndSaysMlrGaveNoAnswer` and `Run_TwoHeadsAndSnipDiffersAfterMlrDeadlocked_Fails` expect an `AssertFailedException` and get the `AssertInconclusiveException` of the missing mlr. The third is probably `Run_TwoHeadsAndOnlySnipDeadlocks_FailsWithoutARepeat`, written the same way; its name is torn apart in the log. macOS has no mlr either.

## Acceptance criteria

- [x] Without `SNIP_UPSTREAM_MILLER` the whole Miller Integration project has no failed test on Windows, and these tests are skipped with the usual message.
- [x] With the pinned mlr they run and pass on Windows and on Linux.
- [x] No other test under `Conformance` expects a failure in a way that a missing upstream breaks; Notes say how that was checked.

## Notes

- The third failed test was `Run_TwoHeadsAndOnlySnipDeadlocks_FailsWithoutARepeat`, as the run's summary says. `Assert.ThrowsExactlyAsync<AssertFailedException>` turned the Inconclusive result of the missing mlr into a failure. The three tests now look for mlr first (`MillerComparer.FindMlrOrEndInconclusive`, which every comparison in `MillerComparer` uses too); what they expect is unchanged.
- With the pinned mlr: all 54 tests of `MillerHeadDifferentialTests` pass on Windows. On Linux (a container) the 11 two-heads and `IsMlrDeadlock` tests pass, the three included. The rest of the class was not run with mlr on Linux.
- Rest of `Conformance`, checked in two ways. Read: every `Assert.Throws*`, `AssertFailedException`, `Assert.Inconclusive` and `catch` in it; only these three tests expected a failure from a comparison that needs an upstream. Run: each of the 13 test projects on Windows without any `SNIP_UPSTREAM_*` variable, no test failed. Skipped of total: Bat 166/166, Csvkit 150/150, Duff 30/30, Eza 147/147, Fd 116/116, Fzf 228/228, Gdu 360/360, Jq 264/264, Miller 2502/2526, Ripgrep 375/377, PseudoTerminal 36/40, harness Integration 0/6, harness unit 0/56. Not run on macOS.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 129e53ac 56565ed3 c5cd81b8.
- 2026-12-24: Doing -> Done. The forced mlr deadlock tests are skipped where the pinned mlr is not installed, and still run and pass with it.
