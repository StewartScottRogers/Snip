---
id: GF-0001
title: Hidden-file options are missing
area: options
key: options:fd:hidden-files
severity: High
status: open
scope: target
introduced-in: fd v8.0.0
opened: 2026-10-01_0900
closed:
regression: false
items: [options:fd:--hidden, options:fd:--no-hidden]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
task: BL-080
tasks: [BL-080]
---
# GF-0001 - Hidden-file options are missing

## Summary

Fixture finding for Export-GapDashboardData.ps1's self-test.

## Evidence

Fixture only; nothing was measured.

## Suggestion

Parse --hidden and --no-hidden in Snip.Fd.Options.UnitLibrary and pass them to the walker.

## Measurements

- 2026-10-01_0900: fixture.

## Log

- 2026-10-01_0900: Opened by the fixture.
