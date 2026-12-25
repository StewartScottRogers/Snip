---
id: BL-613
title: Show the kind and permissions of an entry snip list cannot read as eza does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Metadata.UnitLibrary, Original/Eza/Snip.Eza.Metadata.UnitTests, Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering, Original/Eza/Snip.Eza.Render.UnitTests/Rendering, Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-613 — Show the kind and permissions of an entry snip list cannot read as eza does

## Goal

`snip list` shows an entry that itself cannot be read with the kind and permissions eza 0.23.5 shows for it.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. BL-589 (ADR-0225) lists such an entry instead of ending in
an exception, but three cells still differ from what was measured:
- Linux, `eza -laa ro` where `ro` may be read but not searched (`chmod 444`, not as root): `..` has the kind `?` (`?---------`);
  snip prints `d---------`. `EntryKind` has no unknown kind.
- Linux, `eza -l ro` with a FIFO in `ro`: `|---------`; snip prints `.---------`, because .NET's `FileSystemEntry` tells only links and
  directories apart from files. `eza -1 --classify=always ro` marks it `|` too.
- Windows, `eza -l` over a directory whose files are deleted while it lists: the permissions cell is blank (`      0 -            f1`);
  snip prints `-----`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only entries that cannot be read show it, in one cell. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `snip list -laa` shows `..` of a directory that may not be searched as `?---------` off Windows, pinned by a unit test.
- A named pipe, socket or device that cannot be read keeps the kind its directory records on Linux, pinned by a unit test.
- On Windows an entry deleted since its directory was read has a blank permissions cell, pinned by a unit test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only entries that cannot be read show it, in one cell.
