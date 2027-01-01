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
completed:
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

- [ ] The command above, and the same with `<`, `index` and array subtraction, give jq-1.8.2's output, pinned by tests in `Snip.Jq.Evaluator.UnitTests`.

## Notes

- Stopped here, 2027-01-01. Fixed on `subagent/BL-1052` (4cbf1c2d), not merged; CI not yet finished. Next: merge when it
  passes, tick and close.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: d1f4e725.
