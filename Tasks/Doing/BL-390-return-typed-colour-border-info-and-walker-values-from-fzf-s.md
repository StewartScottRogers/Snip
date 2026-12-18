---
id: BL-390
title: Return typed colour, border, info and walker values from fzf's interactive option checks
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-389]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfColorChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptions.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionSetters.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfValueChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Theme, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Border, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Info, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Walker, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/ThemeTypedTests.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/BorderInfoWalkerTypedTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-390 — Return typed colour, border, info and walker values from fzf's interactive option checks

## Goal

`FzfTheme.From(options)`, `FzfBorderStyle`, `FzfInfoStyle` and `FzfWalkerSettings` give the finder typed values for `--color`, `--border` (and the per-section borders), `--info` and `--walker`, `--walker-root`, `--walker-skip`, built by the same code that ADR-0144's checks run.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfColorChecks.cs` (translating `parseTheme`) and `FzfValueChecks.cs` only validate and keep the value as given. The Render and Source parts need: the colour theme after applying every `--color` occurrence (BL-389's `InteractiveOccurrences`) over the default scheme the terminal's colour depth picks (dark, light, 16, bw, base16 and the named presets), with every element (fg, bg, hl, fg+, bg+, hl+, info, border, prompt, pointer, marker, spinner, header, query, nth, gutter, label, separator, scrollbar, preview-fg, preview-bg, ghost, disabled) as an unset/default/ANSI 0-255/RGB colour plus attributes (bold, dim, underline, italic, reverse, strikethrough); the border style (rounded, sharp, bold, double, block, thinblock, horizontal, vertical, top, bottom, left, right, line, none) per section; the info style (default, right, inline, inline-right, hidden, with an optional prefix); and the walker flags (file, dir, follow, hidden), roots and skipped names. Put new types under `Typed/`, one file per type. Measure what `--color` does with `NO_COLOR` and `--no-color` on the pinned fzf before pinning it.

## Acceptance criteria

- [ ] `FzfThemeTests`-style tests in `Typed/ThemeTypedTests.cs` pin the resolved element colours for `--color=dark`, `--color=light`, `--color=bw`, `--color=fg:1,bg:#102030:bold` over a default, and two repeated `--color` options merging.
- [ ] `Typed/BorderInfoWalkerTypedTests.cs` pins each border name, each `--info` form with and without a prefix, `--walker=file,dir,follow,hidden` and `--walker-skip` lists.
- [ ] No existing Options test changes its expectation.
- [ ] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.RegularExpressions` is not needed; the grammars are the existing checks in this library, which already translate fzf's own parsers. Return typed records from them rather than parse a second time.

- 2026-12-18 (BL-390 run): touches widened by `FzfOptions.cs` and `FzfOptionSetters.cs` (no task in Doing touches them): fzf applies `--color`, `--no-color`, `+2`, `--style`, `--border`/`--no-border` and `--info`/`--no-info`/`--inline-info` in the order read, which `InteractiveSettings` (last value per name) loses, so `FzfOptions.InteractiveOrder` keeps every stored interactive option in order and the typed values fold over it.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2a3cbffb f29e0418 35803a1c 53074091.
