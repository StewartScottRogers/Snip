---
id: BL-676
title: Treat a named pipe, socket or device given as snip disk's root as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-282]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanRoots.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanEntry.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/BrokenLink.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Unix, Original/Gdu/Snip.Gdu.Scanner.UnitTests/ScanRootsTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/InMemoryScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduPipeRootTests.cs, Original/Gdu/Snip.Gdu.UnitTests/InMemoryScanFileSystem.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduPipeRootDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-676 — Treat a named pipe, socket or device given as snip disk's root as gdu does

## Goal

snip disk given a named pipe, socket or device as its only root answers as gdu 6.0.0 does on Linux.

## Context

Measured on Linux (BL-282): `gdu -np t/fifo` prints nothing on stdout, `gdu: cannot read directory '/w/t/fifo': Not a directory` on stderr and exits 0; snip lists `0 B fifo`. gdu (MIT, tag v6.0.0, `internal/stdout/stdout.go` AnalyzePath) measures only a regular file as a file and scans anything else as a directory. SystemScanFileSystem.KindOf calls everything that is not a link or a directory a regular file; `UnixFileStatus.IsRegularFile` (BL-282) now tells them apart. gdu's source also flags a listed socket `@` (not measured).

## Acceptance criteria

- [x] On Linux, snip disk -np on a named pipe, a socket and /dev/null prints what the pinned gdu prints, on both streams, with its exit code.
- [x] On Linux, a listed socket has the flag the pinned gdu gives it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Gdu.Scanner.UnitLibrary.

## Notes

- 2026-12-23 (BL-731): on Linux and macOS a socket is now `ScanEntryKind.Other` (`UnixFileStatus.KindOf`), so a listed one is flagged `@`, not compared with the pinned gdu; what is left is the root.
- 2026-12-23 (BL-731), measured on Linux: a regular file given beside another root (`gdu -np p/ok p/closed`) is listed `!   4.0 KiB`, its own disk usage; snip lists `!       0 B`, as gdu does on Windows (`DirectoryScanner.ScanUnderVirtualTopAsync`).
- 2026-12-24, measured on Linux: gdu has a pipe, socket or device given as a root as a directory it cannot read, also through a link, and refuses it for `-o`; nothing opens it. About 1,400 command lines printed the same in both.
- 2026-12-24: a regular file beside another root (the note above) was right already: BL-598 and BL-731 mended it, `GduNameDifferentialTests` holds it.
- 2026-12-24: `touches` widened: `ScanEntry` tells the kind, `BrokenLink` needs the entry as it is, `GduDiskRun.Export` refuses such a root (after BL-670 landed). `ScanEntryKind.cs` and `SystemScanFileSystem.cs` needed no change.
- 2026-12-24: found and filed: BL-853 (`--db` replaces a pipe), BL-854 (input files through the MCP server), BL-855 (Windows), BL-856 (`/dev/stdin`).

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6af03e97 0a96f3ba f8fd7514.
- 2026-12-24: Doing -> Done. snip disk takes a named pipe, socket or device given as a root for a directory it cannot read, as gdu 6.0.0 does, and never opens it.
