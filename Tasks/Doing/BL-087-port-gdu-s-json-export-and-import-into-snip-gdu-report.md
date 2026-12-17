---
id: BL-087
title: Port gdu's JSON export and import into Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083, BL-086]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json, Original/Gdu/Snip.Gdu.Report.UnitTests/Json]
requirement: none
created: 2026-12-17
completed:
---
# BL-087 — Port gdu's JSON export and import into Snip.Gdu.Report

## Goal

Snip.Gdu.Report writes and reads gdu 6.0.0's JSON export format (-o, -f, --output-attrs) byte for byte.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate report/export.go and report/import.go at the tag, with System.Text.Json. Code in Snip.Gdu.Report.UnitLibrary/Json, tests in Snip.Gdu.Report.UnitTests/Json. Format (Gdu.md, JSON export and import): [1,2,{"progname":"gdu","progver":"v6.0.0","timestamp":N}, then the root object with gdu_asize/gdu_dsize, items, mtime and its children; files have asize/dsize/mtime; each item on its own line. --output-attrs name,asize,dsize,shsize,items,mtime,notreg,ino,dev selects attributes. Take the timestamp from an injected TimeProvider. Import rebuilds Snip.Gdu.Scanner's tree; an unreadable file is Error: opening input file: open <file>: <OS text>.

## Acceptance criteria

- [ ] Exporting fixture t/c gives Gdu.md's measured JSON with the timestamp and mtimes injected, and --output-attrs name,asize gives the measured reduced form.
- [ ] Importing an export gives the same tree back, and a malformed or missing file gives gdu's error message, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Report.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 965b96e7 8e8f3401 f1dc1670.
