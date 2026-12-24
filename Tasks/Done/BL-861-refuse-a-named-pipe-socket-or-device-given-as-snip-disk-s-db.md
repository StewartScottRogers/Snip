---
id: BL-861
title: Refuse a named pipe, socket or device given as snip disk's --db
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-676]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary, Original/Gdu/Snip.Gdu.Storage.UnitTests, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDatabasePathDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-861 — Refuse a named pipe, socket or device given as snip disk's --db

## Goal

`snip disk --db PATH` refuses a named pipe, socket or device at PATH, as gdu 6.0.0 does, and leaves it as it is.

## Context

Measured on Linux (BL-676): `gdu -np --db p d` with `p` a named pipe prints
`Error: refusing to use p as the database: it is not a regular file` and exits 1. `snip disk` lists `d`, exits 0 and puts an SQLite
database in the place of the pipe, so the pipe is lost. gdu looks with `lstat` (`cmd/gdu/app/database.go`, checkSqliteDatabase).
`ScanDatabase.CheckIsGdus` asks `new SystemScanFileSystem(windows)`, which reads through `System.IO` alone and calls each of them a
regular file. `ScanEntry.IsPipeSocketOrDevice` (BL-676) tells them, but only from a `SystemScanFileSystem` that reads `lstat`.

## Acceptance criteria

- [x] On Linux, `snip disk -np --db` on a named pipe, a socket and a link to `/dev/null` prints what the pinned gdu prints, on both streams, with its exit code, in a differential test.
- [x] After each refusal what was at the path is still there, in a test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Gdu.Storage.UnitLibrary.

## Notes

- Never open the path to find out what it is, and never try it on a real device.
- Outcome: ADR-0366. The path is read with `lstat` at the start and again just before each renaming, so what another program puts there during a
  scan stays too. `touches` was widened to the storage library and its tests, a differential test of its own, the upstream page and the ADR index.
- Also fixed there: a scan whose database directory was removed or closed ended with an unhandled exception; `NUL` on Windows, and `-r` with a
  link to nothing, now give gdu's message.
- Left: another program can still lose what it puts at the path between the last look and the renaming.
- `--write-config` and `-l` write in place as gdu does and replace nothing. `-o` loses an existing export when the disk is full: filed as High.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: fb27ec45 292ec226 9c4262a8.
- 2026-12-24: Doing -> Done. snip disk --db refuses and keeps what is no database of gdu's, at the start and just before each renaming (ADR-0366). Gdu comparisons: Windows 271 passed, 89 skipped; Linux 296 passed, 59 skipped, 5 failed (the known archive export rows of BL-166).
