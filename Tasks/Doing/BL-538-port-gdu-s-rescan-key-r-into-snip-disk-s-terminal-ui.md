---
id: BL-538
title: Port gdu's rescan key (r) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534, BL-535]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/RescanAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/RescanActionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-538 — Port gdu's rescan key (r) into snip disk's terminal UI

## Goal

r scans the current directory again and lists it with corrected totals above it, as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text.

## Acceptance criteria

- [ ] Tests pin the listing after a rescan of a directory whose content changed, the ancestors' totals, and esc during the rescan.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 69d89d9a 96de3cbe.
