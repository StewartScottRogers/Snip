---
id: BL-580
title: Port gdu's BadgerDB database (--db x.badger) into snip disk
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-278]
touches: [Original/Gdu/Snip.Gdu.Storage.UnitLibrary/Badger, Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger, Original/Gdu/Snip.Gdu.Storage.UnitLibrary/ScanDatabase.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-580 — Port gdu's BadgerDB database (--db x.badger) into snip disk

## Goal

`snip disk --db x.badger t` stores a scan as a BadgerDB directory and `-r` lists it back, as gdu 6.0.0 does.

## Context

BL-278 ported the SQLite form (ADR-0205); a name ending in `.badger` still answers "not yet ported" through `GduUnportedOptions`. gdu keeps one protobuf record per directory under its path, and the analysis record under `\0analysis` (`pkg/analyze/storage.go`, `storage_codec.go`, `stored.go`, MIT). The store is badger v4.9.6 (Apache-2.0: record its licence before reading its source): MANIFEST, KEYREGISTRY, `.sst`, `.vlog` and DISCARD files. BCL only. Measured by BL-278: a directory holding any other file is refused with `refusing to use bad.badger as the database: foo is not a file of a badger database`; `checkBadgerDatabase` in `cmd/gdu/app/database.go` has the other refusals.

## Acceptance criteria

- [ ] `snip disk -np --db x.badger t`, then `-r`, prints the listing gdu prints for fixture t, and each program reads the database the other wrote (differential test).
- [ ] gdu's refusals of a path that is no badger database match the pinned gdu.
- [ ] The build is clean, the fast tests are green and `Measure-CodeQuality.ps1` passes for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 838da0ba da583a57 72bb0ac9.
