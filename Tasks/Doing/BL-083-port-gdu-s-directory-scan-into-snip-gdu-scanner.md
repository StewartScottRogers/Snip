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
completed:
---
# BL-083 — Port gdu's directory scan into Snip.Gdu.Scanner

## Goal

Snip.Gdu.Scanner scans one or more directories into a tree of items with disk usage, apparent size, item count and latest mtime, as gdu 6.0.0 counts them.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate pkg/analyze (the parallel and sequential analyzers, the Dir/File item types). This task owns the tree model the other gdu parts use, so define it here first. Use System.IO behind a file-system seam (an injected interface) so unit tests run on temporary directories or in memory. Hard links: gdu counts a file with several links once (record inode/device where the BCL exposes them, and the item's flag). Multiple roots are scanned separately under a virtual top level; a root nested in another is the error Error: directory <B> is nested in <A>, scanning both would count it twice. A missing root is an Error: line with exit 1 (OS text differs by platform: pin each platform's answer). Disk usage differs by platform (Windows reports the apparent size for small files; Linux and macOS count allocated blocks): keep each platform's answer in its own test. --sequential, --max-cores, --no-cross and --follow-symlinks belong here; the ignore and age/type/size filters are BL-084, which plugs into a filter seam this task defines.

## Acceptance criteria

- [ ] Scanning Gdu.md's fixture t gives each item's apparent size, item count (a directory counts itself and its descendants, as gdu's items field) and mtime as gdu 6.0.0 reports them in its JSON export.
- [ ] Nested roots and a missing root give gdu's error messages, pinned by unit tests per platform where the text differs.
- [ ] The scan exposes a filter seam (include/exclude per item) that BL-084 implements, and parallel scanning gives the same tree as --sequential.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: bb57d3ac 37c54a3f 1304ea9b b6b5ead5.
