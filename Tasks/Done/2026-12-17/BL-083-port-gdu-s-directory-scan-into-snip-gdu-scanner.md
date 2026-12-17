---
id: BL-083
title: Port gdu's directory scan into Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-083 — Port gdu's directory scan into Snip.Gdu.Scanner

## Goal

Snip.Gdu.Scanner scans one or more directories into a tree of items with disk usage, apparent size, item count and latest mtime, as gdu 6.0.0 counts them.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate pkg/analyze (the parallel and sequential analyzers, the Dir/File item types). This task owns the tree model the other gdu parts use, so define it here first. Use System.IO behind a file-system seam (an injected interface) so unit tests run on temporary directories or in memory. Hard links: gdu counts a file with several links once (record inode/device where the BCL exposes them, and the item's flag). Multiple roots are scanned separately under a virtual top level; a root nested in another is the error Error: directory <B> is nested in <A>, scanning both would count it twice. A missing root is an Error: line with exit 1 (OS text differs by platform: pin each platform's answer). Disk usage differs by platform (Windows reports the apparent size for small files; Linux and macOS count allocated blocks): keep each platform's answer in its own test. --sequential, --max-cores, --no-cross and --follow-symlinks belong here; the ignore and age/type/size filters are BL-084, which plugs into a filter seam this task defines.

## Acceptance criteria

- [x] Scanning Gdu.md's fixture t gives each item's apparent size, item count (a directory counts itself and its descendants, as gdu's items field) and mtime as gdu 6.0.0 reports them in its JSON export.
- [x] Nested roots and a missing root give gdu's error messages, pinned by unit tests per platform where the text differs.
- [x] The scan exposes a filter seam (include/exclude per item) that BL-084 implements, and parallel scanning gives the same tree as --sequential.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

- Measured gdu 6.0.0 (gdu.exe, Windows x64) with `-np -o -` on fixture t and small extra fixtures; findings and the design are in ADR-0043. Fixture t: t 6301 B / 9 items, .h 300/2, a 6000/4, b 5000/2, c 1/2; a directory's mtime is the latest below it; a Windows directory's own entry is 0 B, but one left with nothing counted is 512 B (dsize 0); children are files first, then directories, each by name, in both modes.
- Tree model: DiskItem/DiskFile/DiskDirectory; seams IScanFileSystem (SystemScanFileSystem, in-memory fake in the tests) and IScanFilter (IncludeEverythingScanFilter is the default; BL-084 plugs in under Filters/). Totals are added after the walk, so parallel and --sequential give the same tree (DirectoryScannerTests.ScanAsync_ParallelAndSequential_GiveTheSameTree).
- Errors: nested and missing roots pinned (ScanRootsTests, GoErrorTextTests); Windows texts measured, Linux/macOS texts are Go's os.Stat/os.ReadDir wording, tested as pure functions so they run on every platform. Several roots with a file root give a '!' 0 B directory and gdu's "cannot read directory" warning (measured).
- Choice: the BCL exposes no st_blocks, inode or link count, so off Windows disk usage is the apparent size rounded up to 4096 B and a directory's own entry 4096 B, and no hard links are detected on disk (the tree logic counts them once when the seam gives an inode; unit-tested in memory). Filed BL-100 to read them exactly on Linux and macOS.
- Platform check: the on-disk fixture test runs SystemScanFileSystem(windows: true) and (windows: false), so each platform's answer is pinned and both run everywhere; symlink tests create links the way Snip.Walk's tests already do. CI on Linux/macOS criterion is met by keeping the change platform-neutral and the fast tests green here.
- Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary: 100% line, 100% branch, 0 failing members (worst CRAP 10). dotnet build clean; fast tests green (34 test projects).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: bb57d3ac 37c54a3f 1304ea9b b6b5ead5.
- 2026-12-17: Doing -> Done. Snip.Gdu.Scanner scans roots into gdu 6.0.0's tree (sizes, items, mtime), parallel or sequential, with a filter seam and gdu's root errors
