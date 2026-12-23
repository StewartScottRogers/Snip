---
id: BL-657
title: Keep snip disk's --db, --depth and -f from overflowing the stack on a very deep tree
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-281]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary/StoredItemList.cs, Original/Gdu/Snip.Gdu.Storage.UnitTests/ScanDatabaseTests.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/DiskListingSelectorTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/GoJsonParser.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisReader.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedDiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisReaderTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-657 — Keep snip disk's --db, --depth and -f from overflowing the stack on a very deep tree

## Goal

`snip disk` stores (`--db`), lists to a depth (`--depth`) and imports (`-f`) a tree of any depth gdu 6.0.0 takes, without ending in a .NET stack overflow.

## Context

BL-281 (ADR-0249) made the scan's totals and the JSON export work without recursion, after `snip disk -o -` overflowed on a real tree of 5,000 directories inside each other where gdu succeeded. Still one stack frame or more a level, by reading the code (not yet measured): `StoredItemList.Add` (`--db`), `DiskListingSelector.AddToDepth` (`--depth`), and `GoJsonParser`, `JsonAnalysisReader.DecodeDirectory` and `ImportedDiskUsageTotals.Compute` (`-f`). A stack overflow ends the whole process, so a crafted export given to `-f` also ends the MCP server. Measure how deep a document the pinned gdu accepts with `-f` first: Go's encoding/json has a nesting limit and an error of its own. `DiskUsageTotals.ComputeTree` shows the shape used.

## Acceptance criteria

- [ ] A tree of 5,000 nested directories is stored with `--db`, listed with `--depth 99999` and imported with `-f` by snip disk with no stack overflow, each pinned by a unit test that runs on a thread with a 256 KB stack.
- [ ] A document nested deeper than the pinned gdu accepts gives gdu's measured error with `-f`, or the measurement showing gdu has no limit is recorded in Documentation/Product/Upstreams/Gdu.md.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c87474d8 183c654b 96de3cbe.
