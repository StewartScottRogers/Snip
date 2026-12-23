---
id: BL-296
title: Re-emit active ANSI attributes in snip view's decorated output as bat's vscreen does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/DecoratedBatPrinter.cs, Original/Bat/Snip.Bat.UnitLibrary/LinePainter.cs, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Paging.UnitLibrary/Content, Original/Bat/Snip.Bat.Paging.UnitTests/Content, Original/Bat/Snip.Bat.Decorations.UnitLibrary/Style, Original/Bat/Snip.Bat.Decorations.UnitTests/Style, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0134-bat-command-wiring-without-colour-and-the-features-it-does-not-port-yet.md, Documentation/Planning/Decisions/ADR-0190-snip-view-colours-through-a-line-of-segments-and-leaves-unlicensed-syntaxes-plain.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-296 — Re-emit active ANSI attributes in snip view's decorated output as bat's vscreen does

## Goal

Decorated snip view output that keeps escape sequences (--strip-ansi=never, or auto on Plain Text) writes bat 0.27.0's bytes: each escape passed through, and the active attributes written again before each stretch of text.

## Context

Measured in BL-111: printf '\e[31mred\e[0m\n' | bat --decorations=always --color=never --style=plain prints \e[31m\e[31mred\e[0m\n; snip view prints the line as read. bat's InteractivePrinter walks EscapeSequenceIterator chunks and keeps an AnsiStyle (src/vscreen.rs at a1a7917) whose Display is written before each text chunk. EscapeSequenceScanner (Snip.Bat.Paging) already splits the line; the AnsiStyle model is missing. ADR-0063 left it to the printer.

## Acceptance criteria

- [x] snip view --decorations=always --color=never --style=plain on a file holding \e[31mred\e[0m prints bat 0.27.0's bytes, and so do SGR, OSC 8 hyperlink and reset cases measured with the pinned bat.exe, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- BL-292 moved escape sequences into LinePainter.cs. In colour bat writes \e[31m, then \e[38;2;248;248;242m\e[31mred\e[0m\e[0m (measured).
- `touches` widened: bat ends a hyperlink before each wrap break but not after a wrapped line's last piece, which only
  `LineWrapper` (Decorations) can tell; the differential rows, two ADR consequences and the project's CLAUDE.md followed.
  No other task in Doing named them.
- Measured with bat 0.27.0 (a1a7917): attributes last across lines; only the hyperlink is ended after text; a cut-short
  `38;5` is written as `\e[38;5;m`; `4:3` and a number over 65535 count as a reset; `-H` under the `ansi` theme is the
  same underline attribute, so `\e[24m` or `\e[0m` in the input switches it off. No ADR was needed: this follows bat.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: aa54bfb8 e2545c4f.
- 2026-12-22: Doing -> Done. snip view writes the active attributes again before each text; 70 measured option and fixture pairs and 72 differential tests match bat 0.27.0; 7 affected fast-test projects and every quality gate of the three Bat libraries pass
