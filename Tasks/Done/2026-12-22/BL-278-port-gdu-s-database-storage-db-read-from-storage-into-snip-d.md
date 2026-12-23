---
id: BL-278
title: Port gdu's database storage (--db, --read-from-storage) into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary, Original/Gdu/Snip.Gdu.Storage.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/Snip.Gdu.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduDatabaseTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Snip.Gdu.Scanner.UnitLibrary.csproj, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDatabaseDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions, Snip.slnx]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-278 — Port gdu's database storage (--db, --read-from-storage) into snip disk

## Goal

snip disk --db FILE stores a scan and --read-from-storage lists it back, as gdu 6.0.0 does.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu stores analyses in SQLite (*.sqlite) or BadgerDB (*.badger) (cmd/gdu/app/database.go, pkg/analyze/sqlite, pkg/analyze/badger). Snip takes no package, so the file formats must be read and written by hand in Snip.Gdu.Storage.UnitLibrary; decide in an ADR whether to match the files byte for byte or only gdu's behaviour (a file gdu wrote must read back).

## Acceptance criteria

- [x] snip disk -np --db x.sqlite t then snip disk -np --db x.sqlite -r t prints the listing gdu prints for fixture t.
- [x] The errors of Gdu.md for --db (missing database, --sequential with --db, several roots) match the pinned gdu.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Delivered for SQLite outside the terminal UI (ADR-0205). BadgerDB is BL-580, the terminal UI is BL-581, and sharing the SQLite code with csvkit is BL-582.
- `touches` widened to the wiring (`GduDiskRun`), its tests, the project files a new library needs, the differential test and the documents. No task in Doing names any of them.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 4ebfa673 a01c6e90 96de3cbe.
- 2026-12-22: Doing -> Done. SQLite databases are stored and listed outside the terminal UI, as gdu 6.0.0 does (ADR-0205). BadgerDB (BL-580) and the terminal UI (BL-581) are filed.
