---
id: BL-997
title: Keep the endless-input jq test and the huge-result paint test from timing out on a saturated processor
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Jq/Snip.Jq.UnitTests, Original/Fzf]
requirement: none
created: 2026-12-27
completed:
---
# BL-997 — Keep the endless-input jq test and the huge-result paint test from timing out on a saturated processor

## Goal

Both tests pass on a busy computer and still fail on the fault they name.

## Context

They stop lanes from pushing. `Snip.Jq.UnitTests.Run_InputWithoutEnd_Stops` timed out (120 s) under load on 2026-12-27 in BL-550 and BL-794; alone it passes. `Paint_HugeResult_TakesTimeInLineWithItsLength` (in an fzf test project) passed its 60 s limit once in BL-994; its four rows alone take 5 s. Fix each without weakening what it proves, as BL-550 did for the hostile-pattern test (d27f9180).

## Acceptance criteria

- [ ] Each test still fails on the fault it names, and passes while the processor is saturated; the Notes say how.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 4e85b75b.
