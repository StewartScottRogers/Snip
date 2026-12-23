---
id: BL-766
title: Take every key gdu takes in snip disk's text field: Ctrl+J on Windows and characters past U+FFFF
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-543]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Input, Original/Gdu/Snip.Gdu.Tui.UnitTests/Input, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TextField.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/TextFieldTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-766 — Take every key gdu takes in snip disk's text field: Ctrl+J on Windows and characters past U+FFFF

## Goal

Ctrl+J, and each character past U+FFFF, does in the text field of snip disk what it does in gdu 6.0.0 on the same system.

## Context

Found while porting the filters (BL-543, ADR-0318). In a Windows pseudo-terminal on 2026-12-23 a line feed (Ctrl+J) typed in the name filter of gdu 6.0.0 gave the keys back to the listing, as Enter does. `Input/KeyDecoder.cs` drops it, so the line stays open and what follows is typed.

`KeyDecoder` also drops every character past U+FFFF, because `KeyPress` holds one `char`. The same gdu dropped a typed emoji and a typed U+0301 on Windows, while snip takes U+0301. gdu on Linux and macOS was not measured: measure it there before choosing what snip does.

A typed U+0301 also shows a drawing question. The Windows pseudo-terminal of that measurement gave the mark a column of its own, where `ScreenWriter` counts none, and the footer after the mark looked garbled. The probe read that terminal with a reader that gives a mark no column, so it could not tell what a real terminal shows: look at one before changing `ScreenWriter`.

## Acceptance criteria

- [ ] The Notes say what the pinned gdu does with a line feed, U+0301 and an emoji in the filter line, on Windows and on Linux.
- [ ] Unit tests pin that snip does the same with each, or an ADR says why it does not.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
