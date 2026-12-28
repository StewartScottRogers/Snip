---
id: BL-545
title: Port gdu's export key (E) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Export, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Export, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Snip.Gdu.Tui.UnitLibrary.csproj]
requirement: none
created: 2026-12-22
completed:
---
# BL-545 — Port gdu's export key (E) into snip disk's terminal UI

## Goal

E exports the tree as JSON to a file named in gdu 6.0.0's dialog, and the quit question offers it with Shift+E.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. JsonAnalysisWriter (Snip.Gdu.Report) writes the export. BL-276 left the Shift+E line out of the quit question until this works.

## Acceptance criteria

- [ ] Tests pin the dialog, the file written, the error of a path that cannot be written, and the quit question with its Shift+E line.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 2b07488c 96de3cbe.
