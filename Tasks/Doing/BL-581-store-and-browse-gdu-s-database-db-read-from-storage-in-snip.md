---
id: BL-581
title: Store and browse gdu's database (--db, --read-from-storage) in snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-278, BL-536]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary/ScanDatabase.cs, Original/Gdu/Snip.Gdu.Storage.UnitTests/ScanDatabaseTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduDatabaseTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-581 — Store and browse gdu's database (--db, --read-from-storage) in snip disk's terminal UI

## Goal

In the terminal UI, `snip disk --db FILE t` stores the scan it shows and `snip disk --db FILE -r t` browses the stored one, as gdu 6.0.0 does.

## Context

BL-278 ported both options outside the terminal UI (ADR-0205); in it `GduUnportedOptions.StopsTheTerminalUi` answers "not yet ported". gdu keeps the database in step with the tree: deleting or emptying an item updates its rows and its ancestors (`RemoveItemAndUpdateStats`, `replaceItemAndUpdateStats` in `pkg/analyze/sqlite_storage_items.go`), and a rescan of the root replaces the analysis. A scan the user stops is stored as `stopped` and stays readable. A load failure is shown in the UI. Measure gdu first where the source leaves a doubt.

## Acceptance criteria

- [ ] A unit test stores a scan from the UI and browses it back with `-r`.
- [ ] A unit test shows that an item deleted in the UI is gone from the next `-r`, with its size taken off every directory above.
- [ ] A scan stopped in the UI is stored as `stopped`, and `-r` lists it.
- [ ] The build is clean, the fast tests are green and `Measure-CodeQuality.ps1` passes for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6902a9ef a943fe97 48180fcf 72bb0ac9.
