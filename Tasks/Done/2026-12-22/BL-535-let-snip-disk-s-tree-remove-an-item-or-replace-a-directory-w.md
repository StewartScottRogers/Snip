---
id: BL-535
title: Let snip disk's tree remove an item or replace a directory with a new scan
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskDirectory.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskItem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskDirectoryTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ItemRemovalTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisReader.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedDiskUsageTotals.cs, Documentation/Planning/Decisions/ADR-0197-gdu-s-tree-changes-in-place-and-finds-hard-links-by-walking-it.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-535 — Let snip disk's tree remove an item or replace a directory with a new scan

## Goal

A scanned DiskDirectory can lose a child or have one replaced, with the totals of every directory above it corrected, as gdu's RemoveFile and UpdateStats do.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Needed to show the tree after a delete, an empty or a rescan. Hard links are counted once (the scanner's rule): the totals after a change must follow it as gdu's do.

## Acceptance criteria

- [x] Tests pin sizes, item counts and flags of every ancestor after removing a file, a directory and one of two hard links, and after replacing a directory.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Measured gdu 6.0.0 in a pseudo-terminal by exporting the tree after d, e and r; ADR-0197 records it. Hard links were measured on an imported export with inodes, since gdu knows none on Windows.
- `touches` was widened (no other task in Doing names the files): `DiskUsageTotals.cs` started each recomputation from the entry times, where gdu starts from the times the directories have; `ItemRemovalTotals.cs` holds the hard link rule; the JSON reader now marks a directory that keeps its exported totals on the directory itself, so a rescan leaves them alone.
- For BL-536 and BL-538: change the disk first, then call `DiskDirectory.Remove`, `ReplaceWithEmptyFile` or `ReplaceWithNewScan`. Emptying a directory is `Remove` of each child.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3785c34f 96de3cbe.
- 2026-12-22: Doing -> Done. A scanned tree can lose an item, have a file emptied or take a new scan in place, with every total above corrected as gdu 6.0.0 does.
