---
id: BL-543
title: Port gdu's name and type filters (/, T) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Filtering, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Filtering, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/DirectoryBrowser.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/DirectoryBrowserTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingViewTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-543 — Port gdu's name and type filters (/, T) into snip disk's terminal UI

## Goal

/ filters the listing by name and T by file extension while typing, as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. gdu's footer names the filters in force, the time filter (--since and the rest) included: port that text too.

## Acceptance criteria

- [ ] Tests pin the input line, the rows and footer while filtering, clearing it, and the footer under --since.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1267dd6d 96de3cbe.
