---
id: BL-292
title: Port snip view's colour output: highlighting through themes, coloured decorations, -H and coloured help
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Decorations.UnitLibrary/Style, Original/Bat/Snip.Bat.Decorations.UnitTests/Style]
requirement: none
created: 2026-12-18
completed:
---
# BL-292 — Port snip view's colour output: highlighting through themes, coloured decorations, -H and coloured help

## Goal

snip view -f and --color=always print bat 0.27.0's coloured bytes: syntax highlighting through the chosen theme, the grid, numbers, header and change markers in the theme's gutter colour, -H's highlighted lines, and --help and --list-themes in colour.

## Context

BL-111 (ADR-0134) answers every colour option with "not yet ported" (BatSettings.RefuseWhatIsNotPorted, BatRun.HelpText). The parts exist: Snip.Bat.Syntax's SyntaxLineParser and ScopedTextSplitter, Snip.Bat.Themes' ThemeHighlighter and TerminalEscapes, Decorations' LineChangeMarkers.ColouredMarkerFor. StylePrinter draws no colour yet: bat's Colors::colored (printer.rs) paints grid, rule and numbers in the theme's gutter foreground (Fixed(238) when unset) and the header value bold. Translate InteractivePrinter::print_line's coloured path from src/printer.rs at a1a7917; measure every expected byte with the pinned bat.exe (COLORTERM=truecolor and unset). Bat.md's Colour section lists the first cases.

## Acceptance criteria

- [ ] snip view -f --style=plain -l rust a.txt, -f a.txt (COLORTERM=truecolor and unset) and -f -H 1 a.txt print bat 0.27.0's bytes, pinned by unit tests in Snip.Bat.UnitTests.
- [ ] An unknown --theme with colour on warns as bat does, and --color=always --help prints bat's coloured help, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: 74ec5b24 9b5025c9 e2545c4f.
