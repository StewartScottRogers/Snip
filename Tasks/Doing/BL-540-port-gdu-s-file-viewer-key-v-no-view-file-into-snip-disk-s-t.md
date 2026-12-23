---
id: BL-540
title: Port gdu's file viewer key (v, --no-view-file) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Viewing, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Viewing, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-540 — Port gdu's file viewer key (v, --no-view-file) into snip disk's terminal UI

## Goal

v shows the selected file's content in a scrolling page as gdu 6.0.0 does, compressed files included, and --no-view-file turns it off.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Read the file as it is scrolled, never whole; its bytes must not reach the terminal as escape sequences.

## Acceptance criteria

- [ ] Tests pin the page, scrolling, leaving it, a file that cannot be read, a gzip file, and a file holding escape sequences.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e2978968 96de3cbe.
