---
id: BL-670
title: Print snip disk's --depth and --top listings line by line instead of building them in memory
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/TextListingFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour/ColouredTextListingFormatter.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListing.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/ListingEntry.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-670 — Print snip disk's --depth and --top listings line by line instead of building them in memory

## Goal

`snip disk --depth` and `--top` print their lines as they are made, so memory does not grow with the length of the listing's text.

## Context

Found while doing BL-657 (ADR-0261). `--depth` prints every item's whole path, as gdu does, so a listing can be far larger than its tree: a 160 KB export of 9,997 directories inside each other gives 100 million characters, for which snip used 683 MB (measured on 2026-12-23). Every line's path is held in `ListingEntry.DisplayPath`, then the whole text in one string. Longer names could use up all memory.

## Acceptance criteria

- [ ] `snip disk -np -f` with `--depth 99999` of an export of 9,997 directories inside each other stays under 150 MB of memory on the console host, measured and recorded under Notes, with the bytes it printed before.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 9ff8af65 96de3cbe.
