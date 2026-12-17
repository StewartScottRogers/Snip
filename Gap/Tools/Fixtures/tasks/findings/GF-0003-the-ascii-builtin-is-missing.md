---
id: GF-0003
title: The ascii builtin is missing
area: features
key: features:jq:the-ascii-builtin-is-missing
severity: Low
status: open
scope: target
introduced-in: jq jq-1.5
opened: 2026-10-01_0900
closed:
regression: false
items: [features:jq:builtins:ascii]
touches: [Snip.Fd.UnitLibrary]
task:
tasks: [BL-101]
---
# GF-0003 - The ascii builtin is missing

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test.

## Evidence

Evidence text of GF-0003: `snip find --fixture GF-0003` exits 0 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0003: change Snip.Console so the fixture item measures match.

## Measurements

- 2026-09-25_0900: 1 of 1 items are gaps.
- 2026-10-05_1200: 1 of 1 items are gaps.

## Log

- 2026-10-01_0900: Opened by gap-features.
