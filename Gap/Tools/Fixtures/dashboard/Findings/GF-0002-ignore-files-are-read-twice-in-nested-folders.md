---
id: GF-0002
title: Ignore files are read twice in nested folders
area: behaviour
key: behaviour:fd:nested-ignore-files
severity: Critical
status: open
scope: target
introduced-in: fd v7.0.0
opened: 2026-10-01_0900
closed:
regression: true
items: [behaviour:fd:nested-ignore, behaviour:fd:nested-ignore-hidden, behaviour:fd:nested-ignore-depth]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
task: BL-081
tasks: [BL-081, BL-085]
---
# GF-0002 - Ignore files are read twice in nested folders

## Summary

Fixture finding for Export-GapDashboardData.ps1's self-test.

## Evidence

Fixture only; nothing was measured.

## Suggestion

Read each folder's ignore files once per walk in Snip.Fd.Walk.UnitLibrary.
Keep ".fdignore" handling as it is; see docs\example.

## Measurements

- 2026-10-01_0900: fixture.

## Log

- 2026-10-01_0900: Opened by the fixture.
