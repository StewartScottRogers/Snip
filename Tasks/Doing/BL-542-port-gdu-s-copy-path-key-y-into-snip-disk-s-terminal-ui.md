---
id: BL-542
title: Port gdu's copy path key (y) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/CopyPathAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/CopyPathActionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-542 — Port gdu's copy path key (y) into snip disk's terminal UI

## Goal

y copies the selected item's path to the clipboard as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Measure how gdu copies (a program or an escape sequence) on each platform.

## Acceptance criteria

- [ ] Tests pin what is sent for a path with spaces and non-ASCII letters, and the message shown.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 9cac9999 96de3cbe.
