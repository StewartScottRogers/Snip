---
id: BL-538
title: Port gdu's rescan key (r) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534, BL-535]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/RescanAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/RescanActionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTuiRunTests.cs, Original/Gdu/Snip.Gdu.UnitTests/ScriptedTerminal.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/FixtureTree.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0315-snip-disk-s-r-key-scans-without-checking-first-and-a-stopped-rescan-replaces-the-listing.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-538 — Port gdu's rescan key (r) into snip disk's terminal UI

## Goal

r scans the current directory again and lists it with corrected totals above it, as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text.

## Acceptance criteria

- [x] Tests pin the listing after a rescan of a directory whose content changed, the ancestors' totals, and esc during the rescan.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened: gdu checks no root once its UI runs, which needed `DirectoryScanner.ScanAsDirectoriesAsync` and its use in `GduDiskRun`; the tests' fake disk and terminal had to change between two scans; and the documents that name the UI's keys. No task in Doing names any of these.
- Decided in ADR-0315. Esc during `r` does not keep the old listing: gdu puts what the stopped scan found in its place, and the totals above follow (measured), so Snip does too.
- Compared with the pinned gdu 6.0.0 in a Windows pseudo-terminal, same keys and trees, the text of the screen and the selected row, no colours. Equal: content changed and the totals above; `r` at the root; a directory replaced by a junction or a symbolic link; the root deleted, made again, or replaced by a file; a file given as the root; a directory emptied; sort order, columns and ignored rows kept, first row selected (but for the fixtures' own times); `(multiple)` and one of its roots; an export with `-f`, also one whose path is not on the disk; `-T` and `--min-size`; `r`, `n`, `s` and the down arrow pressed during a rescan; `q` during it; `r` over the help; files written while the rescan runs, then `r` again.
- Equal but for the 512 bytes of an unreadable directory that BL-598 is about, in the apparent size of the footer above it: the directory deleted, renamed, replaced by a file or by a link that leads nowhere, or made unreadable; a root of several deleted; an export whose tree is gone from the disk.
- Esc and Ctrl+C part-way: both programs replace the listing with a part and correct the totals above, and the next `r` lists everything. Which part differs: BL-756.
- Not compared: hard links (gdu knows none on Windows) and names that are not UTF-8 (not bytes there). Unit tests cover both. Nothing was run on Linux or macOS.
- For BL-533 or a later pseudo-terminal task, rescan cases worth adding: content changed in a directory and then the parent's totals; the directory deleted; the root deleted; one of several roots changed, at `(multiple)` and inside it; an export opened with `-f`; `r` with a sort order, columns and an ignored row; on Linux also a hard link shared with the rest of the tree, a name that is not UTF-8 and mode 000. Turn off compression in the fixture's folder on NTFS: gdu and snip count compressed files by what they occupy, which changes once the disk has written them.
- For BL-539 and BL-543, gdu measured alone, as Snip has neither key yet: after `r` a marked row is no longer marked, but the footer still says ` Selected items: 1`; the name filter stays in force and in the footer.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 69d89d9a 96de3cbe.
- 2026-12-23: Doing -> Done. r scans the listed directory again and corrects the totals above it, as gdu 6.0.0 does; what a stopped scan keeps in detail is BL-756.
