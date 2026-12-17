---
id: GF-0007
title: The error text for exit 2 differs
area: exitcodes
key: exitcodes:jq:error-text-2
severity: Medium
status: closed
scope: target
introduced-in: jq jq-1.7
opened: 2026-10-02_0900
closed: 2026-10-05_0900
regression: false
items: [exitcodes:jq:2]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
task: BL-083
tasks: [BL-083]
---
# GF-0007 - The error text for exit 2 differs

## Summary

Fixture finding for Export-GapDashboardData.ps1's self-test.

## Evidence

Fixture only; nothing was measured.

## Suggestion

Copy snip's strerror text for exit 101.

## Measurements

- 2026-10-02_0900: fixture.

## Log

- 2026-10-02_0900: Opened by the fixture.
