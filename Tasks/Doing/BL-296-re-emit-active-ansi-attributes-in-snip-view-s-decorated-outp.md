---
id: BL-296
title: Re-emit active ANSI attributes in snip view's decorated output as bat's vscreen does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/DecoratedBatPrinter.cs, Original/Bat/Snip.Bat.UnitLibrary/LinePainter.cs, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Paging.UnitLibrary/Content, Original/Bat/Snip.Bat.Paging.UnitTests/Content]
requirement: none
created: 2026-12-18
completed:
---
# BL-296 — Re-emit active ANSI attributes in snip view's decorated output as bat's vscreen does

## Goal

Decorated snip view output that keeps escape sequences (--strip-ansi=never, or auto on Plain Text) writes bat 0.27.0's bytes: each escape passed through, and the active attributes written again before each stretch of text.

## Context

Measured in BL-111: printf '\e[31mred\e[0m\n' | bat --decorations=always --color=never --style=plain prints \e[31m\e[31mred\e[0m\n; snip view prints the line as read. bat's InteractivePrinter walks EscapeSequenceIterator chunks and keeps an AnsiStyle (src/vscreen.rs at a1a7917) whose Display is written before each text chunk. EscapeSequenceScanner (Snip.Bat.Paging) already splits the line; the AnsiStyle model is missing. ADR-0063 left it to the printer.

## Acceptance criteria

- [ ] snip view --decorations=always --color=never --style=plain on a file holding \e[31mred\e[0m prints bat 0.27.0's bytes, and so do SGR, OSC 8 hyperlink and reset cases measured with the pinned bat.exe, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- BL-292 moved escape sequences into LinePainter.cs. In colour bat writes \e[31m, then \e[38;2;248;248;242m\e[31mred\e[0m\e[0m (measured).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: aa54bfb8 e2545c4f.
