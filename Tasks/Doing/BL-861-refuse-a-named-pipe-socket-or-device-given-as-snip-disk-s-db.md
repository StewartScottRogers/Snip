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
completed:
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

- [ ] On Linux, `snip disk -np --db` on a named pipe, a socket and a link to `/dev/null` prints what the pinned gdu prints, on both streams, with its exit code, in a differential test.
- [ ] After each refusal what was at the path is still there, in a test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Gdu.Storage.UnitLibrary.

## Notes

- Never open the path to find out what it is, and never try it on a real device.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: fb27ec45 292ec226 9c4262a8.
