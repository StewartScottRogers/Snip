---
id: GF-0008
title: LS_COLORS wildcards differ
area: environment
key: environment:fd:ls-colors-wildcards
severity: Medium
status: closed
scope: target
introduced-in: fd v8.0.0
opened: 2026-10-01_0900
closed: 2026-10-01_0900
regression: false
items: [environment:fd:LS_COLORS]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
task: BL-084
tasks: [BL-084]
---
# GF-0008 - LS_COLORS wildcards differ

## Summary

Fixture finding for Export-GapDashboardData.ps1's self-test.

## Evidence

Fixture only; nothing was measured.

## Suggestion

Match snip's NO_PROXY wildcard rules.

## Measurements

- 2026-10-01_0900: fixture.

## Log

- 2026-10-01_0900: Opened by the fixture.
