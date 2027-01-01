---
id: BL-1052
title: snip json compares large integer literals as doubles, so different numbers are equal
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary, Original/Jq/Snip.Jq.Evaluator.UnitTests]
requirement: none
created: 2027-01-01
completed: 2027-01-01
---
# BL-1052 — snip json compares large integer literals as doubles, so different numbers are equal

## Goal

`snip json` compares and sorts number literals as jq 1.8.2 does, however many digits they have.

## Context

Wrong result in ordinary use (64-bit identifiers). Measured against the pinned jq-1.8.2 on Windows, found in BL-1048:
`jq -n -c '[9007199254740993 == 9007199254740992, ([9007199254740993,9007199254740992]|sort)]'` gives
`[false,[9007199254740992,9007199254740993]]`; `snip json` gives `[true,[9007199254740993,9007199254740992]]`.
Start at `Engine/JqValueEquality.cs` (`AreEqualScalars` compares `JqNumber.Value`) and `Engine/JqValueOrder.cs`.
`--run-tests` uses the same equality, so it passes a test jq fails.

## Acceptance criteria

- [x] The command above, and the same with `<`, `index` and array subtraction, give jq-1.8.2's output, pinned by tests in `Snip.Jq.Evaluator.UnitTests`.

## Notes

- 2027-01-01: merged into `work/dark-factory`; every Windows and Linux job of its CI and Integration runs passed.
- Fixed in `Engine/JqNumberComparison.cs`: two literals compare as exact decimals, a computed number as a double, as
  measured with jq-1.8.2. Equality and ordering both use it.
- The full build, `Test-Affected.ps1`, `Measure-CodeQuality.ps1` and the differential tests were not run on the lane's
  computer: they build the library an antivirus detects (BL-1045). Only the Jq projects were built and tested there;
  CI on the branch verifies the rest. Integrate and move to Done once it passes.
## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: d1f4e725.
- 2027-01-01: Doing -> Done. Large number literals compare exactly, as jq 1.8.2 does; merged, Windows and Linux CI passed.
