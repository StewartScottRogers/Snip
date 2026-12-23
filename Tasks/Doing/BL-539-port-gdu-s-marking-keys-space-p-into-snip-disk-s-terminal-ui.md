---
id: BL-539
title: Port gdu's marking keys (space, p) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-536]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Marking, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Marking, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingRowFormatter.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingRowFormatterTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-539 — Port gdu's marking keys (space, p) into snip disk's terminal UI

## Goal

Space marks items, d, e and D act on all marked ones, and p prints their paths after quitting, as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. No test may delete, move or run anything outside a temporary folder it made; unit tests use a fake file system.

## Acceptance criteria

- [ ] Tests pin the marked column and colours, the question for several items, and what p prints after quitting.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3c8f7273 96de3cbe.
