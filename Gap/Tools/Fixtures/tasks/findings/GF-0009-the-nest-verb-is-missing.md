---
id: GF-0009
title: The nest verb is missing
area: features
key: features:Miller:the-nest-verb-is-missing
severity: High
status: open
scope: target
introduced-in: Miller v6.0.0
opened: 2026-10-01_0900
closed:
regression: false
items: [features:Miller:verbs:nest]
touches: [Snip.Fd.UnitLibrary]
task: BL-104
tasks: [BL-104]
---
# GF-0009 - The nest verb is missing

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test.

## Evidence

Evidence text of GF-0009: `snip find --fixture GF-0009` exits 0 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0009: change Snip.Console so the fixture item measures match.

## Measurements

- 2026-10-01_0900: 1 of 1 items are gaps.

## Log

- 2026-10-01_0900: Opened by gap-features.
