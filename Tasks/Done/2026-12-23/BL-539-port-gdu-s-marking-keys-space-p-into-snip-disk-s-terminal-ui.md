---
id: BL-539
title: Port gdu's marking keys (space, p) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-536]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Marking, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Marking, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingRowFormatter.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingRowFormatterTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/SortAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/RescanAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/RescanActionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/ButtonDialog.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TuiTheme.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-539 — Port gdu's marking keys (space, p) into snip disk's terminal UI

## Goal

Space marks items, d, e and D act on all marked ones, and p prints their paths after quitting, as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. No test may delete, move or run anything outside a temporary folder it made; unit tests use a fake file system.

## Acceptance criteria

- [x] Tests pin the marked column and colours, the question for several items, and what p prints after quitting.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened: the question for several items has coloured text (`ButtonDialog`, `TuiTheme`), sorting and a rescan unmark
  (`SortAction`, `RescanAction`), and the documents that name the UI's keys and the ADR.
- Decided in ADR-0316: which items the keys act on, stopping at the first failure, and that a rescan leaves no marks, unlike gdu.
- Not drawn yet: the footer's ` Selected items: N` and the blue after the end of a marked row's text. Both are in `ListingView`, which
  BL-543 was changing: BL-765. The tests here pin the mark's column and the colours of the row's own text.
- `D` acts on marked items once BL-537 ports it, through `MarkedItemSelection.MarkedOrSelectedItems`.
- Compared with the pinned gdu 6.0.0 in a Windows pseudo-terminal, same keys and trees: the screen's text, some screens' colours, and
  what was left on the disk. Equal but for the two things above: marking, unmarking and the last row; entering, leaving and sorting;
  columns and ignored rows; one and several items deleted or emptied; no, Esc and "don't ask me again"; marked items deleted, renamed
  or replaced by a junction or directory before the action; a marked junction and symbolic link (the target stayed); the parent directory
  replaced by a junction; a failure at the first item, a later one, and inside a directory; several roots; an export;
  `--since`; quitting during a deletion; `p` pressed again, with nothing marked, before deleting, and with q, Q and Ctrl+C.
- One repeated case (deleting two items) differed in some runs, where the screen was read before gdu had drawn it; it was equal in others.
- `p` with standard output a file: the same bytes, also for names holding a newline, a tab, ESC and other control characters. At a
  Windows terminal Snip writes `?` for non-ASCII characters (ADR-0141), gdu the characters.
- Other differences seen: `--ctrl-c-quits` (ADR-0316); under `--no-delete`, how long the header's message stays after a second key (not
  changed here); the line break of a long question (BL-574).
- For BL-543, gdu measured alone: opening `/` keeps the marks, and every change of its text, Esc too, clears them. So a marked item that the
  new text hides is no longer marked, and `d` asks about the selected row only. Items marked while a filter is in force are deleted as
  usual. `e` and `T` were not measured. Snip also never acts on a marked item that is not listed.
- `r` over marks was compared and differs on purpose (ADR-0316). Nothing was run on Linux or macOS; that a marked name that is not UTF-8 refuses all is a unit test.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3c8f7273 96de3cbe.
- 2026-12-23: Doing -> Done. Space marks items, d and e act on all marked ones and p prints their paths; the footer's count and the blue fill are BL-765.
