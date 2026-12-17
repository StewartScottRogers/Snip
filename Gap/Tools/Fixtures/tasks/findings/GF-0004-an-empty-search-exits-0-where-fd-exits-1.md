---
id: GF-0004
title: An empty search exits 0 where fd exits 1
area: behaviour
key: behaviour:fd:an-empty-search-exits-0-where-fd-exits-1
severity: Critical
status: open
scope: target
introduced-in: fd v8.0.0
opened: 2026-10-01_0900
closed:
regression: false
items: [behaviour:fd:no-match]
touches: [Snip.Fd.UnitLibrary]
task:
tasks: [BL-102]
---
# GF-0004 - An empty search exits 0 where fd exits 1

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test.

## Evidence

Evidence text of GF-0004: `snip find --fixture GF-0004` exits 0 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0004: change Snip.Console so the fixture item measures match.

## Measurements

- 2026-10-05_1200: 1 of 1 items are gaps.

## Log

- 2026-10-01_0900: Opened by gap-behaviour.
