---
id: BL-580
title: Port gdu's BadgerDB database (--db x.badger) into snip disk
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-278]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary, Original/Gdu/Snip.Gdu.Storage.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduCommand.cs, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduBadgerDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-580 — Port gdu's BadgerDB database (--db x.badger) into snip disk

## Goal

`snip disk --db x.badger t` stores a scan as a BadgerDB directory and `-r` lists it back, as gdu 6.0.0 does.

## Context

BL-278 ported the SQLite form (ADR-0205); a name ending in `.badger` still answers "not yet ported" through `GduUnportedOptions`. gdu keeps one protobuf record per directory under its path, and the analysis record under `\0analysis` (`pkg/analyze/storage.go`, `storage_codec.go`, `stored.go`, MIT). The store is badger v4.9.6 (Apache-2.0: record its licence before reading its source): MANIFEST, KEYREGISTRY, `.sst`, `.vlog` and DISCARD files. BCL only. Measured by BL-278: a directory holding any other file is refused with `refusing to use bad.badger as the database: foo is not a file of a badger database`; `checkBadgerDatabase` in `cmd/gdu/app/database.go` has the other refusals.

## Acceptance criteria

- [x] `snip disk -np --db x.badger t`, then `-r`, prints the listing gdu prints for fixture t, and each program reads the database the other wrote (differential test).
- [x] gdu's refusals of a path that is no badger database match the pinned gdu.
- [x] The build is clean, the fast tests are green and `Measure-CodeQuality.ps1` passes for the libraries changed.

## Notes

- Touches widened: GduDiskRun.cs and GduCommand.cs held the route to "not yet ported" (edited after BL-549 was Done); the rest of the storage library (ScanDatabase, AnalysisRecord, CLAUDE.md), help, tests, licence record and notices follow from the port.
- Done (ADR-0565): both programs read each other's databases, compared by GduBadgerDifferentialTests with pinned gdu 6.0.0 on Windows; the Linux and macOS behaviour (LOCK by process number) is not measured. badger v4.9.6 is Apache-2.0, recorded before its source was read.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 838da0ba da583a57 72bb0ac9.
- 2026-12-27: Doing -> Done. snip disk reads and writes gdu's BadgerDB database (ADR-0565); differential tests with gdu 6.0.0 pass.
