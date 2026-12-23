---
id: BL-582
title: Share the SQLite b-tree and record code of snip csv and snip disk in one Shared library
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-278]
touches: [Shared/Sqlite, Snip.slnx, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests, Original/Gdu/Snip.Gdu.Storage.UnitLibrary, Original/Gdu/Snip.Gdu.Storage.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-582 — Share the SQLite b-tree and record code of snip csv and snip disk in one Shared library

## Goal

One library under `Shared/` reads and writes SQLite pages, b-trees and records, and both `Snip.Csvkit.Sqlite` and `Snip.Gdu.Storage` use it.

## Context

BL-278 wrote a small SQLite reader and writer in `Original/Gdu/Snip.Gdu.Storage.UnitLibrary/Sqlite`, because csvkit's (ADR-0172, ADR-0174) loads into a SQL session and one upstream never references another (ADR-0004, ADR-0205). The varints, records, page cells, overflow chains and tree building are the same format twice. csvkit's side is the stricter reader and supports other page sizes and encodings when writing; start from it. Error texts differ per port and stay there.

## Acceptance criteria

- [ ] Neither port has its own varint, record, page or b-tree code.
- [ ] The existing tests of both ports pass with their expected texts and bytes unchanged.
- [ ] A database of some thousand rows written through each port passes a real SQLite `PRAGMA integrity_check`.
- [ ] `Measure-CodeQuality.ps1` passes for every library changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
