---
id: BL-779
title: Count compressed, sparse and online-only files on Windows by the space they take in snip disk, as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Windows, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Windows, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed:
---
# BL-779 — Count compressed, sparse and online-only files on Windows by the space they take in snip disk, as gdu does

## Goal

On Windows, `snip disk` gives a compressed or sparse file the disk usage that gdu 6.0.0 gives it, and an online-only file none.

## Context

Found by BL-540: of files on an NTFS-compressed volume, the pinned gdu's export gave `"asize":28893,"dsize":12288` and snip's `"asize":28893,"dsize":28893`, so bars, order and totals differ. gdu's `pkg/analyze/dir_windows.go` (MIT, v6.0.0) asks `GetCompressedFileSizeW` for a file with the compressed or sparse attribute that is no link, and counts 0 for one with a recall attribute (online-only OneDrive files). `SystemScanFileSystem.cs` takes `FileInfo.Length`. `Documentation/Product/Upstreams/Gdu.md` says that on Windows both sizes are equal: that held only for the files measured there.

## Acceptance criteria

- [ ] Tests pin the disk usage of a compressed, a sparse, an online-only and a plain file, and of one whose size on disk cannot be read.
- [ ] The export of a directory holding a compressed and a sparse file equals the pinned gdu's.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: bb02df20 74a7b326 96de3cbe.
