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
completed:
---
# BL-109 — Port the TextMate theme reader and ANSI colour writer into Snip.Bat.Themes

## Goal

Snip.Bat.Themes reads a .tmTheme file, resolves the style of a scope stack by TextMate selector scoring, and writes bat 0.27.0's ANSI escapes: 24-bit when COLORTERM is truecolor or 24bit, else 8-bit, the ansi and base16 themes' special colours, and --italic-text.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate syntect's src/highlighting (theme.rs, theme_set.rs, selector matching; MIT) and bat's src/terminal.rs. Read the plist XML with System.Xml. Bat.md's Colour section: grid \\e[38;2;131;148;150m, Monokai Extended text \\e[38;2;248;248;242m, 8-bit \\e[38;5;231m with COLORTERM empty. Tests use themes written for the tests. Code in Engine, tests in Engine.

## Acceptance criteria

- [ ] A test theme's scope selectors resolve to the style syntect gives (specificity and exclusion), pinned by unit tests.
- [ ] 24-bit, 8-bit, ansi and base16 escapes and italic on and off match bytes measured from bat 0.27.0, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c18168e 175753eb 1760cfc9.
