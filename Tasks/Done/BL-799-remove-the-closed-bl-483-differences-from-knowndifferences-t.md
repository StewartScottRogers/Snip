---
id: BL-799
title: Remove the closed BL-483 and BL-484 differences from KnownDifferences.txt
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-483, BL-484, BL-703]
touches: [Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-799 — Remove the closed BL-483 and BL-484 differences from KnownDifferences.txt

## Goal

`KnownDifferences.txt` no longer lists the `snip search` differences that BL-483 (three) and BL-484 (one) closed.

## Context

BL-483 closed them, but could not change the file: BL-703 was in progress and names it in its `touches`. The line starts with
`search: --json gives binary_offset as null` and ends with `(BL-483)`. The differential cases are already in RipgrepOptionDifferentialTests.
BL-484 closed the line that starts with `search: --stats and --json count other bytes searched than rg` and ends with `(BL-484)`, and could
not change the file for the same reason.

## Acceptance criteria

- [x] No line of `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` names BL-483 or BL-484.
- [x] The tests of Snip.Conformance.UnitTests pass.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Done with BL-485, which changes the same file. Criteria at claim: 609a4ef8 587e5074.
- 2026-12-24: Doing -> Done. The lines are gone and the tests pass.
