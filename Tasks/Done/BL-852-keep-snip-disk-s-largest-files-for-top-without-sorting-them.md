---
id: BL-852
title: Keep snip disk's largest files for --top without sorting them again for each file
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/TopFileList.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/DiskListingSelectorTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduListingOutputTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonExportShape.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonExportTopFiles.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonExportShapeTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-852 — Keep snip disk's largest files for --top without sorting them again for each file

## Goal

`snip disk --top N` takes time in line with the tree, whatever N is, prints the bytes it prints now, and can be cancelled while it looks for the files.

## Context

Found while doing BL-670. `TopFileList.Add` sorts the whole kept list again for every file that joins it, so the time grows with N times the number of files. Measured on Windows (Release build, 100,000 files of 0 to 299 bytes, a busy computer): `--top 1000` took 6.4 s where gdu 6.0.0 took 1.4 s, and `--top 10000` was stopped unfinished after 90 s where gdu took 58 s. The walk does not look at the cancellation token either, so a call through the MCP server goes on after it is cancelled. A heap, or a binary search for the place, needs no new sort. Which of equal files is kept, and their order, must stay as the tests pin them; BL-606 is about that order.

## Acceptance criteria

- [x] `--top 10000` over 100,000 files takes at most twice the time of `--top 10`, measured and recorded under Notes, with the bytes it printed before for `--top` 1, 10, 1000 and 5000.
- [x] A unit test shows that a run cancelled while it looks for the largest files stops.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `TopFileList` now keeps the files in a heap (`PriorityQueue`); of files that tie on size and name, the one that joined first is the smaller, as the stable sort had it.
- `touches` widened to the callers, so that the token reaches the walk: `GduDiskRun` (listing and export), `JsonExportShape` and `JsonExportTopFiles` (an export's `--top` walks the same way), and their tests. No other task in Doing named them.
- Measured on Windows, Release build, 100,000 files of 0 to 299 bytes, seven other lanes running, `snip disk -n -p -c --top N`, five runs turn about: `--top 10` median 1.8 s (1.3 to 4.0), `--top 10000` median 2.1 s (1.7 to 2.8).
- Unchanged build on the same tree: `--top 1000` 9.1 s, `--top 5000` 158 s. Its output for `--top` 1, 10, 1000 and 5000, with and without `-a`, is byte for byte the changed build's (`cmp`).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5c63d288 0b03ffd4 96de3cbe.
- 2026-12-27: Doing -> Done. --top keeps its files in a heap and the walk stops when cancelled
