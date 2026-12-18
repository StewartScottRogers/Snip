---
id: BL-100
title: Read exact disk usage, inode, device and link count on Linux and macOS in Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Unix, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix]
requirement: none
created: 2026-12-17
completed:
---
# BL-100 — Read exact disk usage, inode, device and link count on Linux and macOS in Snip.Gdu.Scanner


## Goal

On Linux and macOS, SystemScanFileSystem reports each entry's disk usage from its allocated blocks (st_blocks * 512), a directory's own size from stat, and the inode, device and link count, so gdu 6.0.0's disk usage and hard-link counting are exact there.

## Context

ADR-0043 (BL-083): the base class library exposes none of these, so the scanner approximates Unix disk usage as the apparent size rounded up to 4096 bytes and a directory's own entry as 4096 bytes, and detects no hard links. Read them through interop with libc's stat/lstat (LibraryImport, AOT-compatible; struct layouts differ between Linux x64, Linux arm64 and macOS), or another BCL-only route; never a package. The tree already counts a file whose ScanEntry has an Inode and LinkCount above 1 once and flags it H (DiskUsageTotals). Put the Unix reader in its own files under Unix/; a class that runs only off Windows may carry ExcludeFromCodeCoverage with the justification other Unix-only readers use (see Shared/Walk/Snip.Walk.UnitLibrary/UnixFollowedFile.cs), since coverage is measured on Windows.

## Acceptance criteria

- [ ] On Linux and macOS a unit test (OSCondition excluding Windows) shows a file's DiskUsage equals its allocated blocks times 512 and a directory's own ApparentSize equals its stat size.
- [ ] On Linux and macOS two hard links to one file in a scanned temporary directory count the file's size once and are both flagged H.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 7afba63c 78c55b81 b6b5ead5.
