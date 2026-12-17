---
id: BL-110
title: Embed bat's licensed themes and port theme selection and --list-themes into Snip.Bat.Themes
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-109]
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection, Original/Bat/Snip.Bat.Themes.UnitLibrary/Assets, Original/Bat/Snip.Bat.Themes.UnitLibrary/Snip.Bat.Themes.UnitLibrary.csproj, Original/Bat/Snip.Bat.Themes.UnitTests/Selection, Original/Bat/Snip.Bat.Themes.UnitLibrary/Engine/PropertyListReader.cs, Original/Bat/Snip.Bat.Themes.UnitTests/Engine/PropertyListReaderTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-110 — Embed bat's licensed themes and port theme selection and --list-themes into Snip.Bat.Themes

## Goal

Snip.Bat.Themes embeds every theme Bat.md marks Embed yes, selects one as bat 0.27.0 does (--theme, --theme-light, --theme-dark, BAT_THEME*, default Monokai Extended with no terminal to ask) and prints --list-themes.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/theme.rs and the theme parts of src/assets.rs. bat --list-themes prints 27 names piped; an unknown --theme with colour on warns [bat warning]: Unknown theme 'nosuch', using default. and exits 0 (Bat.md). Embed as resources (AOT-safe) with their notices in an acknowledgements resource.

## Acceptance criteria

- [x] Every theme Bat.md marks Embed yes loads, and --list-themes prints bat 0.27.0's names for them, pinned by a unit test.
- [x] Theme selection and the unknown-theme warning match bat 0.27.0, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary passes every gate.

## Notes

- Done (ADR-0056): `Assets/Themes` holds the 27 `.tmTheme` files bat 0.27.0's build ends up with, fetched from each submodule's pinned commit (Bat.md), the last of each stem in syntect's walk order, with bat's patches applied where they take effect (1337, Monokai Extended, TwoDark; the OneHalfDark patch is overridden by the unpatched vscode copy, measured: a JSON key is string-coloured). Notices in `Assets/Acknowledgements.txt`. All are `EmbeddedResource`s.
- `Selection/`: `ThemePreference` (bat's keywords), `ThemeOptions.FromArguments` (command line over `BAT_THEME*`), `ThemeSelector` (theme.rs with no terminal to ask: auto and auto:always give Monokai Extended, auto:system warns on every platform), `EmbeddedThemes` (names in ordinal order, `Load`, `Resolve` = get_theme with the deprecated ansi-dark/ansi-light and Unknown theme warnings, name sanitized as sanitize_for_terminal), `ThemeListing` (uncoloured --list-themes; names only when piped, with (default) marks otherwise).
- Measured with bat 0.27.0: --list-themes piped prints the 27 names and no marks; unknown --theme warns only with colour on; `--theme=` gives no warning; auto:system warns twice with --list-themes (the hub calls `SelectThemeName` twice to match).
- Touches widened to `Engine/PropertyListReader.cs` and its tests: Nord.tmTheme has a comment before its XML declaration, which XmlReader refused; the declaration is now dropped before parsing. No task in Doing on the shared branch names those files.
- Left to BL-111 (the command hub): the coloured --list-themes (needs the highlighter and a Rust preview), --acknowledgements, and calling these parts from the options.
- Build clean, fast tests green (Snip.Bat.Themes.UnitTests 151), Measure-CodeQuality -Library Snip.Bat.Themes.UnitLibrary: 100% line and branch, 0 failing members. Platform-neutral: embedded resources and strings only.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ffa380be 7146e4b3 1760cfc9.
- 2026-12-17: Doing -> Done. Snip.Bat.Themes embeds bat 0.27.0's 27 themes with their notices, chooses one as bat does and writes --list-themes
