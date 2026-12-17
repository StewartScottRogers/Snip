---
id: BL-110
title: Embed bat's licensed themes and port theme selection and --list-themes into Snip.Bat.Themes
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-109]
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection, Original/Bat/Snip.Bat.Themes.UnitLibrary/Assets, Original/Bat/Snip.Bat.Themes.UnitLibrary/Snip.Bat.Themes.UnitLibrary.csproj, Original/Bat/Snip.Bat.Themes.UnitTests/Selection]
requirement: none
created: 2026-12-17
completed:
---
# BL-110 — Embed bat's licensed themes and port theme selection and --list-themes into Snip.Bat.Themes

## Goal

Snip.Bat.Themes embeds every theme Bat.md marks Embed yes, selects one as bat 0.27.0 does (--theme, --theme-light, --theme-dark, BAT_THEME*, default Monokai Extended with no terminal to ask) and prints --list-themes.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/theme.rs and the theme parts of src/assets.rs. bat --list-themes prints 27 names piped; an unknown --theme with colour on warns [bat warning]: Unknown theme 'nosuch', using default. and exits 0 (Bat.md). Embed as resources (AOT-safe) with their notices in an acknowledgements resource.

## Acceptance criteria

- [ ] Every theme Bat.md marks Embed yes loads, and --list-themes prints bat 0.27.0's names for them, pinned by a unit test.
- [ ] Theme selection and the unknown-theme warning match bat 0.27.0, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ffa380be 7146e4b3 1760cfc9.
