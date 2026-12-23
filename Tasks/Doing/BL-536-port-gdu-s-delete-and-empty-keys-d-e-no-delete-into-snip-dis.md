---
id: BL-536
title: Port gdu's delete and empty keys (d, e, --no-delete) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534, BL-535]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-536 — Port gdu's delete and empty keys (d, e, --no-delete) into snip disk's terminal UI

## Goal

d deletes and e empties the selected item after gdu's question, and --no-delete turns both off, as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. No test may delete, move or run anything outside a temporary folder it made; unit tests use a fake file system. gdu refuses to delete under some filters and can delete in the background with a status line: measure and port or file. Marked items are the marking task's.

## Acceptance criteria

- [ ] Tests pin the question, its default answer (no), the tree after deleting and emptying, the error dialog of an item that cannot be deleted, and the --no-delete message.
- [ ] A test pins that a symbolic link is deleted itself, never what it points at.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 95040393 09048edf 96de3cbe.
