---
id: BL-799
title: Remove the closed BL-483 differences from KnownDifferences.txt
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-483, BL-703]
touches: [Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-799 — Remove the closed BL-483 differences from KnownDifferences.txt

## Goal

`KnownDifferences.txt` no longer lists the three `snip search` differences that BL-483 closed.

## Context

BL-483 closed them, but could not change the file: BL-703 was in progress and names it in its `touches`. The line starts with
`search: --json gives binary_offset as null` and ends with `(BL-483)`. The differential cases are already in RipgrepOptionDifferentialTests.

## Acceptance criteria

- [ ] No line of `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` names BL-483.
- [ ] The tests of Snip.Conformance.UnitTests pass.

## Notes

## Log

- 2026-12-23: Created.
