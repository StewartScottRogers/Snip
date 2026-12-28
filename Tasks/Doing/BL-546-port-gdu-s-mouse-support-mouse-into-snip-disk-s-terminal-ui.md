---
id: BL-546
title: Port gdu's mouse support (--mouse) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Input, Original/Gdu/Snip.Gdu.Tui.UnitTests/Input, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/ScreenWriter.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Screen/ScreenWriterTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-546 — Port gdu's mouse support (--mouse) into snip disk's terminal UI

## Goal

With --mouse, clicks and the wheel select, open and scroll as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text.

## Acceptance criteria

- [ ] Tests pin the escape sequences that turn the mouse on and off, and a click, a double click, a right click and the wheel.
- [ ] GduUnportedOptions no longer refuses --mouse.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 580601e1 4445c96c 96de3cbe.
