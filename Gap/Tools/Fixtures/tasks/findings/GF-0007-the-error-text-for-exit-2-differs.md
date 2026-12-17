---
id: GF-0007
title: The error text for exit 2 differs
area: exitcodes
key: exitcodes:jq:the-error-text-for-exit-2-differs
severity: Medium
status: closed
scope: target
introduced-in: jq jq-1.5
opened: 2026-10-01_0900
closed:
regression: false
items: [exitcodes:jq:2]
touches: [Snip.Fd.UnitLibrary]
task:
tasks: []
---
# GF-0007 - The error text for exit 2 differs

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test.

## Evidence

Evidence text of GF-0007: `snip find --fixture GF-0007` exits 0 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0007: change Snip.Console so the fixture item measures match.

## Measurements

- 2026-10-01_0900: 0 of 1 items are gaps.

## Log

- 2026-10-01_0900: Opened by gap-exitcodes.
