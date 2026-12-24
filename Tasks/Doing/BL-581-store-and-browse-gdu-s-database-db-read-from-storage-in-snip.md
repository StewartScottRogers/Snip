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

**State on 2026-12-23, stopped for a reboot. This is on branch `subagent/BL-581` only, not on `work/dark-factory`.** The code
below is written and the three gdu libraries build without warnings. Nothing has tested it: no test was written or run, the quality gates were not
measured, and `snip disk` was never run with it. No criterion is ticked.

Written:

- `DatabaseFileWriter` (new) writes the database whole and renames it over the old one, one write at a time, none after `Close`. After a
  deletion it writes only if the file is what this run last read or wrote, can be opened for writing and has no `-journal` or `-wal` beside it.
- `ScanDatabase`: `StoreScan` for a scan that can be stopped (`stopped`), `StoreChanges` after a deletion, `Close`. The rows of a stored tree
  are written back as they are, so which hard link is counted does not change.
- Terminal UI: `TuiDatabase`, `StartedDeletion` (tree and database follow the disk, also when the UI ends first), `StoredItemCheck` (below), `r` scans
  the whole root when there is a database, and no question before quitting after a long scan.
- `GduDiskRun`, `GduTuiRun`, `GduUnportedOptions`: `--db` and `-r` reach the UI.

Measured from the pinned gdu 6.0.0 in a Windows pseudo-terminal, on trees made for it:

- A database that cannot be loaded is **not** shown in the UI, as Context says, but is an `Error: reading stored analysis: ...` line and exit 1.
- `d` and `e` change the rows and every total above; an emptied file is stored with the zero time. Deleting in a read-only database deletes on the
  disk but leaves the item listed, and says nothing.
- `r` in a subdirectory scans the whole root, lists its top, and keeps the name filter. With `-r` it replaces the database.
- A stopped scan is listed by `-r` in the UI. After quitting during a scan, `-r` says that the stored analysis is incomplete.
- With `-r`, `d` on what was stored as a file and is now a directory deletes the directory with what is in it. A root that is a file is
  listed empty. A root that is gone makes `d` fail, and `r` then lists nothing.

Decided, for ADR-0328 (reserved, not written yet):

- On a listing from `-r`, until `r`, an item is deleted or emptied only if it and everything below it still has the stored kind, size and time, and
  nothing was added. gdu does not look. A junction is refused too until `r`.
- A failed update of the database is shown. gdu only logs it.
- Rewriting drops triggers, views and other indexes, and never runs them. gdu would run a trigger (read from its source, not measured).
- From the source: gdu keeps the inode of an emptied hard link in its row, snip does not.

Next:

1. Run snip and gdu in turn on the same database, both ways. The first such run was stopped before it gave a result.
2. Write the tests: storage, `StoredItemCheck`, `StartedDeletion`, rescan, quitting while deleting and while storing, a refused
   `SideEffectGate`, a locked, read-only, changed or foreign database, a full disk. `GduDatabaseTests.Run_DatabaseInTheTerminalUi_IsNotYetPorted` now describes
   the old behaviour and has to be replaced.
3. Write ADR-0328 and its index row; update `GduAiHelp` (it still says that `--db` does not work in the UI), `Gdu.md`, ADR-0205's scope and the `CLAUDE.md` files.
4. Quality gates, `Test-Affected.ps1`, `Integrate-Task.ps1`.

`touches` was widened to the files of the UI and storage libraries that deleting and rescanning change; no task in Doing names them.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6902a9ef a943fe97 48180fcf 72bb0ac9.
