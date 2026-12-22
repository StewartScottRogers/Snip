---
id: BL-292
title: Port snip view's colour output: highlighting through themes, coloured decorations, -H and coloured help
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Decorations.UnitLibrary/Style, Original/Bat/Snip.Bat.Decorations.UnitTests/Style, Original/Bat/Snip.Bat.Paging.UnitLibrary/Content, Original/Bat/Snip.Bat.Paging.UnitTests/Content, Original/Bat/Snip.Bat.Syntax.UnitLibrary, Original/Bat/Snip.Bat.Syntax.UnitTests, Original/Bat/Snip.Bat.Themes.UnitLibrary/Engine, Original/Bat/Snip.Bat.Themes.UnitTests/Engine, Conformance/Bat, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-292 — Port snip view's colour output: highlighting through themes, coloured decorations, -H and coloured help

## Goal

snip view -f and --color=always print bat 0.27.0's coloured bytes: syntax highlighting through the chosen theme, the grid, numbers, header and change markers in the theme's gutter colour, -H's highlighted lines, and --help and --list-themes in colour.

## Context

BL-111 (ADR-0134) answers every colour option with "not yet ported" (BatSettings.RefuseWhatIsNotPorted, BatRun.HelpText). The parts exist: Snip.Bat.Syntax's SyntaxLineParser and ScopedTextSplitter, Snip.Bat.Themes' ThemeHighlighter and TerminalEscapes, Decorations' LineChangeMarkers.ColouredMarkerFor. StylePrinter draws no colour yet: bat's Colors::colored (printer.rs) paints grid, rule and numbers in the theme's gutter foreground (Fixed(238) when unset) and the header value bold. Translate InteractivePrinter::print_line's coloured path from src/printer.rs at a1a7917; measure every expected byte with the pinned bat.exe (COLORTERM=truecolor and unset). Bat.md's Colour section lists the first cases.

## Acceptance criteria

- [x] snip view -f --style=plain -l rust a.txt, -f a.txt (COLORTERM=truecolor and unset) and -f -H 1 a.txt print bat 0.27.0's bytes, pinned by unit tests in Snip.Bat.UnitTests.
- [x] An unknown --theme with colour on warns as bat does, and --color=always --help prints bat's coloured help, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- Decisions and measured coverage: ADR-0190. bat's own syntax test sources: 224 of 252 files match; the rest is BL-529 and the unlicensed syntaxes.
- `touches` widened (no other task in Doing named these): the highlighter's first real use showed pattern translations that .NET could not compile or read otherwise (Snip.Bat.Syntax), a missing gutterSettings fallback (Snip.Bat.Themes) and man-page overstriking (Snip.Bat.Paging).
- Two older expectations changed. StylePrinterTests' "a" with no component and no wrapping now expects "a", not "a\n": the rule BL-111 measured moved there from the hub. OnigurumaPatternTranslatorTests' unclosed "[[x]" now gives "[x", which does not compile, as Oniguruma refuses the pattern.
- For BL-293 to BL-298: the hub's CLAUDE.md names the file each step of a line lives in.
- Checked: build 0 warnings, fast tests 31,173 passed and 0 failed; the five changed Bat libraries at 100% line and branch coverage, 0 failing members; differential tests against the pinned bat.exe.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: 74ec5b24 9b5025c9 e2545c4f.
- 2026-12-22: Doing -> Done. snip view -f and --color=always print bat 0.27.0's highlighting, decorations, -H, help and theme list; remaining highlighting differences are a follow-up
