---
id: BL-557
title: Select, undo and move by words in snip disk's text field, as tview does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TextField.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/TextFieldTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Input, Original/Gdu/Snip.Gdu.Tui.UnitTests/Input]
requirement: none
created: 2026-12-22
completed:
---
# BL-557 — Select, undo and move by words in snip disk's text field, as tview does

## Goal

The text fields of snip disk's terminal UI (the name and type filters, the export's file name) select, undo and move by words with the keys tview's InputField has.

## Context

ADR-0200 lists this as a known difference. TextField in Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets has the plain editing keys only; KeyDecoder drops the sequences of Ctrl+Left, Ctrl+Right, Shift and an arrow, Alt+B and Alt+F, and the undo keys. tview v0.42.0's inputfield.go and textarea.go (MIT, may be read) say which keys there are; the pinned gdu 6.0.0 decides: measure each key in a pseudo-terminal first.

## Acceptance criteria

- [ ] Unit tests pin moving by words, selecting, replacing a selection, undo and redo in TextField with the results measured from gdu 6.0.0.
- [ ] KeyDecoder tests pin the keys that do it, and in the listing those keys do nothing.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Gdu.Tui.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
