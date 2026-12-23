---
id: BL-536
title: Port gdu's delete and empty keys (d, e, --no-delete) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534, BL-535]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiSessionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-536 — Port gdu's delete and empty keys (d, e, --no-delete) into snip disk's terminal UI

## Goal

d deletes and e empties the selected item after gdu's question, and --no-delete turns both off, as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. No test may delete, move or run anything outside a temporary folder it made; unit tests use a fake file system. gdu refuses to delete under some filters and can delete in the background with a status line: measure and port or file. Marked items are the marking task's.

## Acceptance criteria

- [x] Tests pin the question, its default answer (no), the tree after deleting and emptying, the error dialog of an item that cannot be deleted, and the --no-delete message.
- [x] A test pins that a symbolic link is deleted itself, never what it points at.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Decisions and known differences: ADR-0204. Widened `touches`: TuiSessionTests used d as its example of a key not ported, and the documents and the ADR describe the new keys. No other task in Doing names them.
- gdu 6.0.0 and snip were driven with the same keys in a Windows pseudo-terminal on temporary trees: questions, refusals, errors, totals and what was left on the disk agree. The junction flag differs (BL-344), and so does one line break.
- Checked: solution build without warnings, format clean, 32,503 fast tests passed; one fzf time-limit test (Reset_HundredThousandItems...) failed under load and passed alone. Snip.Gdu.Tui at 100% line and branch, worst complexity 10.
- `delete-in-background` with its status line is filed as BL-573, the line break as BL-574; until then it deletes with the box.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 95040393 09048edf 96de3cbe.
- 2026-12-22: Doing -> Done. d and e delete and empty the selected item in snip disk's terminal UI as gdu does, and --no-delete turns both off
