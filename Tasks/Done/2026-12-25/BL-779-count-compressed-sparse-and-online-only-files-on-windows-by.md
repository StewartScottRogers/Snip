---
id: BL-779
title: Count compressed, sparse and online-only files on Windows by the space they take in snip disk, as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Windows, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Windows, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Documentation/Product/Upstreams/Gdu.md, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSizeOnDiskDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/Snip.Conformance.Gdu.IntegrationTests.csproj, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-779 — Count compressed, sparse and online-only files on Windows by the space they take in snip disk, as gdu does

## Goal

On Windows, `snip disk` gives a compressed or sparse file the disk usage that gdu 6.0.0 gives it, and an online-only file none.

## Context

Found by BL-540: of files on an NTFS-compressed volume, the pinned gdu's export gave `"asize":28893,"dsize":12288` and snip's `"asize":28893,"dsize":28893`, so bars, order and totals differ. gdu's `pkg/analyze/dir_windows.go` (MIT, v6.0.0) asks `GetCompressedFileSizeW` for a file with the compressed or sparse attribute that is no link, and counts 0 for one with a recall attribute (online-only OneDrive files). `SystemScanFileSystem.cs` takes `FileInfo.Length`. `Documentation/Product/Upstreams/Gdu.md` says that on Windows both sizes are equal: that held only for the files measured there.

## Acceptance criteria

- [x] Tests pin the disk usage of a compressed, a sparse, an online-only and a plain file, and of one whose size on disk cannot be read.
- [x] The export of a directory holding a compressed and a sparse file equals the pinned gdu's.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened: the second criterion needs a differential test, which shares `NtfsFile` through the project file; `KnownDifferences.txt` had a line this makes imprecise; `CLAUDE.md` says never to open a file to size it; `SideEffectCatalogue.cs` lists the Windows function asked, which only reads.
- gdu asks by a path that Windows changes, so a compressed file whose name ends in a dot or space gets its neighbour's size, and `NUL` 0. snip gives the file's own, as decided in BL-918.
- Windows lets a program set the recall-on-open attribute, so that is compared with gdu on a real file. Recall-on-data-access cannot be set, and is tested with attributes alone.
- Speed, Release, five runs each: a folder of 5.8 GB on a compressed disk took 1.1 to 1.3 s before and 1.3 to 1.6 s after, gdu 1.7 to 3.6 s (first run of each left out); a folder without such files took the same as before.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: bb02df20 74a7b326 96de3cbe.
- 2026-12-25: Doing -> Done. Compressed and sparse files count by the bytes they occupy, online-only ones as 0, as gdu does.
