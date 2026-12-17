---
id: GF-0001
title: Hidden-file options are missing
area: options
key: options:fd:hidden-file-options-are-missing
severity: Critical
status: open
scope: target
introduced-in: fd v8.0.0
opened: 2026-10-01_0900
closed:
regression: false
items: [options:fd:--hidden, options:fd:--no-hidden]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests, Gap/Tools]
task:
tasks: []
---
# GF-0001 - Hidden-file options are missing

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test.

## Evidence

Evidence text of GF-0001: `snip find --fixture GF-0001` exits 0 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0001: change Snip.Console so the fixture item measures match.

## Measurements

- 2026-10-01_0900: 2 of 2 items are gaps.

## Log

- 2026-10-01_0900: Opened by gap-options.
