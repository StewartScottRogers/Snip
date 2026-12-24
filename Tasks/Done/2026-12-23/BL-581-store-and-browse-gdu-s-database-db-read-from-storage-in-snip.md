---
id: BL-581
title: Store and browse gdu's database (--db, --read-from-storage) in snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-278, BL-536]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary/ScanDatabase.cs, Original/Gdu/Snip.Gdu.Storage.UnitTests/ScanDatabaseTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduDatabaseTests.cs, Original/Gdu/Snip.Gdu.Storage.UnitLibrary, Original/Gdu/Snip.Gdu.Storage.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-581 — Store and browse gdu's database (--db, --read-from-storage) in snip disk's terminal UI

## Goal

In the terminal UI, `snip disk --db FILE t` stores the scan it shows and `snip disk --db FILE -r t` browses the stored one, as gdu 6.0.0 does.

## Context

BL-278 ported both options outside the terminal UI (ADR-0205); in it `GduUnportedOptions.StopsTheTerminalUi` answers "not yet ported". gdu keeps the database in step with the tree: deleting or emptying an item updates its rows and its ancestors (`RemoveItemAndUpdateStats`, `replaceItemAndUpdateStats` in `pkg/analyze/sqlite_storage_items.go`), and a rescan of the root replaces the analysis. A scan the user stops is stored as `stopped` and stays readable. A load failure is shown in the UI. Measure gdu first where the source leaves a doubt.

## Acceptance criteria

- [x] A unit test stores a scan from the UI and browses it back with `-r`.
- [x] A unit test shows that an item deleted in the UI is gone from the next `-r`, with its size taken off every directory above.
- [x] A scan stopped in the UI is stored as `stopped`, and `-r` lists it.
- [x] The build is clean, the fast tests are green and `Measure-CodeQuality.ps1` passes for the libraries changed.

## Notes

Context is wrong in one place: gdu does **not** show a load failure in the UI. It prints `Error: reading stored analysis: ...` and exits 1 before
the UI starts (measured). snip does the same. No criterion says otherwise.

What was measured, what was decided and where snip differs from gdu on purpose is in ADR-0328.

Compared with the pinned gdu 6.0.0 in Windows pseudo-terminals, on trees made for it: one program stored a scan, the other browsed it with `-r`,
deleted a directory and emptied a file, and the first listed it again. Both ways round the screens, the metadata and the rows but for their ids
were the same. No Integration test does this yet: that is a task of its own. In `snip.exe` itself, a directory replaced by a junction, a root
replaced by a junction and a directory with a new file in it were each refused, with the disk and the database unchanged.

Not measured: a full disk (the database is written beside the old one and renamed, as since BL-278), a database locked while gdu runs, and `snip disk`'s
UI on Linux and macOS, where only the unit tests run, in CI.

`touches` was widened to the files of the UI and storage libraries that deleting and rescanning change; no task in Doing names them.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6902a9ef a943fe97 48180fcf 72bb0ac9.
- 2026-12-23: Doing -> Done. The terminal UI stores, browses and updates gdu's database; compared with the pinned gdu both ways.
