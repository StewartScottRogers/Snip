---
id: GF-0003
title: The new FD_CONFIG variable is missing
area: environment
key: environment:fd:fd-config
severity: High
status: open
scope: newest
introduced-in: fd v9.9.10
opened: 2026-10-06_0900
closed:
regression: false
items: [environment:fd:FD_CONFIG]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
task:
tasks: []
---
# GF-0003 - The new FD_CONFIG variable is missing

## Summary

Fixture finding for Export-GapDashboardData.ps1's self-test.

## Evidence

Fixture only; nothing was measured.

## Suggestion

Read FD_CONFIG in Snip.Fd.UnitLibrary as fd v9.9.10 documents it.

## Measurements

- 2026-10-06_0900: fixture.

## Log

- 2026-10-06_0900: Opened by the fixture.
