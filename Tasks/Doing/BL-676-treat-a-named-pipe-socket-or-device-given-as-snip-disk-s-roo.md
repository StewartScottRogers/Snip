---
id: BL-676
title: Treat a named pipe, socket or device given as snip disk's root as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-282]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanRoots.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanEntryKind.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix]
requirement: none
created: 2026-12-23
completed:
---
# BL-676 — Treat a named pipe, socket or device given as snip disk's root as gdu does

## Goal

snip disk given a named pipe, socket or device as its only root answers as gdu 6.0.0 does on Linux.

## Context

Measured on Linux (BL-282): `gdu -np t/fifo` prints nothing on stdout, `gdu: cannot read directory '/w/t/fifo': Not a directory` on stderr and exits 0; snip lists `0 B fifo`. gdu (MIT, tag v6.0.0, `internal/stdout/stdout.go` AnalyzePath) measures only a regular file as a file and scans anything else as a directory. SystemScanFileSystem.KindOf calls everything that is not a link or a directory a regular file; `UnixFileStatus.IsRegularFile` (BL-282) now tells them apart. gdu's source also flags a listed socket `@` (not measured).

## Acceptance criteria

- [ ] On Linux, snip disk -np on a named pipe, a socket and /dev/null prints what the pinned gdu prints, on both streams, with its exit code.
- [ ] On Linux, a listed socket has the flag the pinned gdu gives it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Gdu.Scanner.UnitLibrary.

## Notes

- 2026-12-23 (BL-731): on Linux and macOS a socket is now `ScanEntryKind.Other` (`UnixFileStatus.KindOf`), so a listed one is flagged `@`, not compared with the pinned gdu; what is left is the root.
- 2026-12-23 (BL-731), measured on Linux: a regular file given beside another root (`gdu -np p/ok p/closed`) is listed `!   4.0 KiB`, its own disk usage; snip lists `!       0 B`, as gdu does on Windows (`DirectoryScanner.ScanUnderVirtualTopAsync`).

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6af03e97 0a96f3ba f8fd7514.
