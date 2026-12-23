---
id: BL-547
title: Read gdu's style and sorting settings into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Options.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TuiTheme.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/TuiThemeTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingRowFormatter.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingRowFormatterTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiOptions.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-547 — Read gdu's style and sorting settings into snip disk's terminal UI

## Goal

The config file's style: and sorting: settings change the UI as in gdu 6.0.0: colours, bar percentages, item count bars, the first sort order.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. configuration.md at v6.0.0 lists the keys. BL-276 reads neither section.

## Acceptance criteria

- [ ] Tests pin a config file with every style: and sorting: key against the frame gdu draws.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7e2e9e61 96de3cbe.
