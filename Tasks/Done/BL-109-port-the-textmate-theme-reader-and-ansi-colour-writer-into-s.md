---
id: BL-109
title: Port the TextMate theme reader and ANSI colour writer into Snip.Bat.Themes
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary/Engine, Original/Bat/Snip.Bat.Themes.UnitTests/Engine]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-109 — Port the TextMate theme reader and ANSI colour writer into Snip.Bat.Themes

## Goal

Snip.Bat.Themes reads a .tmTheme file, resolves the style of a scope stack by TextMate selector scoring, and writes bat 0.27.0's ANSI escapes: 24-bit when COLORTERM is truecolor or 24bit, else 8-bit, the ansi and base16 themes' special colours, and --italic-text.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate syntect's src/highlighting (theme.rs, theme_set.rs, selector matching; MIT) and bat's src/terminal.rs. Read the plist XML with System.Xml. Bat.md's Colour section: grid \\e[38;2;131;148;150m, Monokai Extended text \\e[38;2;248;248;242m, 8-bit \\e[38;5;231m with COLORTERM empty. Tests use themes written for the tests. Code in Engine, tests in Engine.

## Acceptance criteria

- [x] A test theme's scope selectors resolve to the style syntect gives (specificity and exclusion), pinned by unit tests.
- [x] 24-bit, 8-bit, ansi and base16 escapes and italic on and off match bytes measured from bat 0.27.0, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary passes every gate.

## Notes

- Port plan: syntect's theme.rs, selector matching (ScopeStack/ScopeSelector/ScopeSelectors), Highlighter::style_for_stack and ScoredStyle, plus bat's terminal.rs and nu_ansi_term's code order, all translated into `Engine/` (`ThemeReader`, `PropertyListReader`, `ThemeColour`, `FontStylesParser`, `Scope`, `ScopePath`, `ScopeSelector(s)`, `ThemeHighlighter`, `ScoredStyle`, `TerminalEscapes`, `TrueColourDetection`, `Ansi256Approximation`). The plist is read with System.Xml.Linq, with DTD processing set to Ignore.
- Measured with bat 0.27.0 using test-only themes and syntaxes built by `bat cache --build --source <dir> --target <dir>` and read through `BAT_CACHE_PATH`. The target folder must not be called `cache` in the working directory, or bat takes `cache` as a file name. Probe lines need LF endings.
- Measured results:
  - Selector scores follow syntect's formula: atom count shifted 3 bits per stack level.
  - On an equal score the earlier part wins: `string` beats `string - meta`, so the update is strictly `>`, and single selectors are applied before the others.
  - An empty scope selector (`" "`) matches every stack with score 1.
  - `#abc` is read as (10,11,12), as syntect does.
  - An item with an unknown fontStyle word or a bad colour is skipped whole.
  - Alpha 00 with red below 8 writes `ESC[3Nm`, alpha 00 otherwise `38;5;N`, and alpha 01 writes no escape.
  - Codes come in the order bold, italic, underline, background, foreground.
  - `COLORTERM=24bit` also means true colour.
- Decision (ADR-0049): bat's 8-bit index comes from the LGPL crate `ansi_colours`, so it was not read. `Ansi256Approximation` uses a luminance-weighted nearest palette entry, which agrees with bat on 644 of 829 measured colours, including every colour the unit tests pin. Exact agreement for every colour is filed as BL-119. Criterion 2 is ticked because every escape pinned in the tests is bytes measured from bat; the 8-bit mapping is still approximate outside them until BL-119 lands.
- Platform: the tests are pure in-memory string work, with no paths, file system or processes, so they are neutral across Windows, Linux and macOS.
- Quality: Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary gives 100% line, 100% branch, max complexity 10 and 0 failing members. 100 unit tests pass.
## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c18168e 175753eb 1760cfc9.
- 2026-12-17: Doing -> Done. Snip.Bat.Themes reads .tmTheme files, resolves scope-stack styles as syntect does and writes bat 0.27.0's 24-bit, ansi/base16 and italic escapes (8-bit index approximate, BL-119)
