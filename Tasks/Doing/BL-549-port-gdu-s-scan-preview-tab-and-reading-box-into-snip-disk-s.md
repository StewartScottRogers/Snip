---
id: BL-549
title: Port gdu's scan preview (Tab) and reading box into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/ProgressBox.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/ProgressBoxTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-549 — Port gdu's scan preview (Tab) and reading box into snip disk's terminal UI

## Goal

Tab lists what a running scan has found so far, and -f shows gdu 6.0.0's Reading analysis box while it reads.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. The scanner builds its tree on several threads: the preview needs a consistent copy.

## Acceptance criteria

- [ ] Tests pin the listing previewed during a scan, going back to the progress box, and the reading box.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: f14c8bdf 96de3cbe.
