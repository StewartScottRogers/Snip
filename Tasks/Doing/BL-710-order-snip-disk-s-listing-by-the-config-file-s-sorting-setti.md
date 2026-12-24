---
id: BL-710
title: Order snip disk's listing by the config file's sorting: settings
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-285]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/ListingOptions.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-710 — Order snip disk's listing by the config file's sorting: settings

## Goal

snip disk -np lists a directory in the order the config file's `sorting:` settings ask for, as gdu 6.0.0 does.

## Context

Found while comparing BL-285 with the pinned gdu. snip reads `sorting: by:` and `order:` but the listing stays largest first. Measured with gdu 6.0.0: `by: name` lists names descending, `by: name, order: asc` ascending, `by: mtime` newest first, `by: itemCount` most items first, `order: asc` alone smallest first, an unknown `by:` as size; `--reverse-sort` turns each round. BL-547 covers the terminal UI only.

## Acceptance criteria

- [ ] For by: size, name, mtime, itemCount and an unknown word, each with no order, asc and desc, with and without --reverse-sort, snip disk -np prints what the pinned gdu prints.
- [ ] Unit tests pin those orders.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0addee22 08e6760e 96de3cbe.
