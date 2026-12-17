---
id: GF-0008
title: The LS_COLORS wildcard differs
area: environment
key: environment:fd:the-ls-colors-wildcard-differs
severity: Medium
status: open
scope: target
introduced-in: fd v8.0.0
opened: 2026-10-01_0900
closed:
regression: false
items: [environment:fd:LS_COLORS]
touches: [Snip.Fd.UnitLibrary]
task:
tasks: []
---
# GF-0008 - The LS_COLORS wildcard differs

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test.

## Evidence

Evidence text of GF-0008: `snip find --fixture GF-0008` exits 0 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0008: change Snip.Console so the fixture item measures match.

## Measurements

- 2026-10-01_0900: 1 of 1 items are gaps.

## Log

- 2026-10-01_0900: Opened by gap-environment.
