---
id: BL-657
title: Keep snip disk's --db, --depth and -f from overflowing the stack on a very deep tree
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-281]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary/StoredItemList.cs, Original/Gdu/Snip.Gdu.Storage.UnitTests/ScanDatabaseTests.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/DiskListingSelectorTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/GoJsonParser.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisReader.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedDiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisReaderTests.cs, Original/Gdu/Snip.Gdu.Storage.UnitLibrary/StoredTree.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskItemOrder.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/NestedDirectories.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedFiles.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedNames.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedParent.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/GoJsonParserTests.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/SmallStack.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskItem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/TreePath.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/NestedDirectories.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/TreePathTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduExportDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-657 — Keep snip disk's --db, --depth and -f from overflowing the stack on a very deep tree

## Goal

`snip disk` stores (`--db`), lists to a depth (`--depth`) and imports (`-f`) a tree of any depth gdu 6.0.0 takes, without ending in a .NET stack overflow.

## Context

BL-281 (ADR-0249) made the scan's totals and the JSON export work without recursion, after `snip disk -o -` overflowed on a real tree of 5,000 directories inside each other where gdu succeeded. Still one stack frame or more a level, by reading the code (not yet measured): `StoredItemList.Add` (`--db`), `DiskListingSelector.AddToDepth` (`--depth`), and `GoJsonParser`, `JsonAnalysisReader.DecodeDirectory` and `ImportedDiskUsageTotals.Compute` (`-f`). A stack overflow ends the whole process, so a crafted export given to `-f` also ends the MCP server. Measure how deep a document the pinned gdu accepts with `-f` first: Go's encoding/json has a nesting limit and an error of its own. `DiskUsageTotals.ComputeTree` shows the shape used.

## Acceptance criteria

- [x] A tree of 5,000 nested directories is stored with `--db`, listed with `--depth 99999` and imported with `-f` by snip disk with no stack overflow, each pinned by a unit test that runs on a thread with a 256 KB stack.
- [x] A document nested deeper than the pinned gdu accepts gives gdu's measured error with `-f`, or the measurement showing gdu has no limit is recorded in Documentation/Product/Upstreams/Gdu.md.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

Reproduced on 2026-12-23 with the console host on Windows, before the change (exit -1073741571, `Stack overflow.`): `-f` with 5,000 directories inside each other, and with 20,000 `[` or `{"a":`; `--sequential` on 5,000 real directories inside each other, which this task did not name and which is fixed here. `--db` and `--depth` on the same 5,000 real directories finished: they recursed, but the main thread's stack was enough.

The pinned gdu reads 10,000 arrays and objects open inside each other, so 9,997 directories below the top one, and then gives `Error: reading analysis: exceeded max depth`.

`touches` widened: the scan's own recursion, one path kept per imported or stored item (memory in the square of the file's size), and a checked sum that ended an import of huge sizes with an exception. No other task in Doing named these files.

Walks looked at and found without recursion: `DiskUsageTotals`, `ItemRemovalTotals`, `ArchiveBrowser`, `ArchiveTree`, `JsonAnalysisWriter`, `JsonExportTopFiles`, `StoredTree`, `SqliteDatabaseReader`, `SqliteTreeWriter` (one frame per b-tree level) and `ItemDeleter`. Filed: BL-669 (config file YAML, overflows), BL-670 (memory of a `--depth` listing), BL-671 (two unhandled exceptions).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c87474d8 183c654b 96de3cbe.
- 2026-12-23: Doing -> Done. Deep trees no longer overflow the stack in -f, --db, --depth and --sequential; -f has gdu's depth limit. 144 differential tests and all quality gates pass.
