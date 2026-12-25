---
id: BL-765
title: Draw gdu's count of marked items and the blue of marked rows in snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-539, BL-543]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingViewTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed:
---
# BL-765 — Draw gdu's count of marked items and the blue of marked rows in snip disk's terminal UI

## Goal

snip disk's terminal UI shows how many items are marked, and fills a marked row with blue, as gdu 6.0.0 does.

## Context

Left out of BL-539 (ADR-0316) because BL-543 was changing `ListingView` at the time. Measured from gdu 6.0.0 on Windows:

- While `MarkedItems` is not empty, the footer starts ` Selected items: N` before ` Total disk usage: `. That text is in the bar's own
  colours (`theme.Bar`), also with `--no-color`; the number is in the footer's number colour. Under a name filter it follows the filter's text.
- The blue (`theme.MarkedRow`) of a marked, not ignored row goes on to one column past the longest row (`width + 1`), as the
  selected row's colour does. `ListingRowFormatter` already colours the row's own text.
- After a rescan Snip has no marks (ADR-0316), so it shows no count where gdu shows a stale one.

## Acceptance criteria

- [ ] Tests pin the footer with marked items, with and without colours, and how far a marked row's blue goes.
- [ ] The same keys in gdu 6.0.0 and snip in a pseudo-terminal give the same footer and cell colours with items marked.
- [ ] ADR-0316 no longer lists the two as differences.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 3885e99e aebefbdb 975bd423 96de3cbe.
