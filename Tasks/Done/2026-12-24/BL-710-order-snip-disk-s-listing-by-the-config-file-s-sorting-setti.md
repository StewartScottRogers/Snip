---
id: BL-710
title: Order snip disk's listing by the config file's sorting: settings
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-285]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-710 — Order snip disk's listing by the config file's sorting: settings

## Goal

snip disk -np lists a directory in the order the config file's `sorting:` settings ask for, as gdu 6.0.0 does.

## Context

Found while comparing BL-285 with the pinned gdu. snip reads `sorting: by:` and `order:` but the listing stays largest first. Measured with gdu 6.0.0: `by: name` lists names descending, `by: name, order: asc` ascending, `by: mtime` newest first, `by: itemCount` most items first, `order: asc` alone smallest first, an unknown `by:` as size; `--reverse-sort` turns each round. BL-547 covers the terminal UI only.

## Acceptance criteria

- [x] For by: size, name, mtime, itemCount and an unknown word, each with no order, asc and desc, with and without --reverse-sort, snip disk -np prints what the pinned gdu prints.
- [x] Unit tests pin those orders.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `ListingOptions` already ordered by `SortBy` and `SortOrder`; `GduDiskRun.ListingOf` never gave them. Two lines pass them on, so `ListingOptions.cs` needed no change.
- `touches` widened to the AI help, gdu's differential tests and `Gdu.md`, which now say and check the order; no other task in Doing names them.
- Measured on Windows with gdu 6.0.0: 422 command lines gave the same bytes and exit code. They cover each key with no order, asc, desc, `up` and `ASC`; other letter case, wrong types and repeated keys; `--reverse-sort`, `--top`, `-s`, `--depth`, `-a`, `-C`, `-f` and several roots; and options against the same settings in the file. 12 JSON exports were the same but for the time: sorting does not change an export.
- gdu reads `by` and `order` in exact letter case. Ties go by name in the same direction as the key. `--top` ignores the sorting.
- A compressed file still has another disk usage than in gdu (BL-779), so a size order can differ on a compressed volume.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0addee22 08e6760e 96de3cbe.
- 2026-12-24: Doing -> Done. snip disk's listing follows the config file's sorting: by and order, as gdu 6.0.0's does.
