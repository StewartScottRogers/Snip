---
id: BL-362
title: Add Snip.Fzf.Render: fzf's colour theme as resolved terminal styles
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-390, BL-394]
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Snip.Fzf.Render.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme, Original/Fzf/Snip.Fzf.Render.UnitTests/Snip.Fzf.Render.UnitTests.csproj, Original/Fzf/Snip.Fzf.Render.UnitTests/Theme]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-362 — Add Snip.Fzf.Render: fzf's colour theme as resolved terminal styles

## Goal

`Original/Fzf/Snip.Fzf.Render.UnitLibrary` exists with `FzfStyles`: every element of fzf's theme (prompt, pointer, marker, match highlight, current line, header, info, border, spinner, query, separator, scrollbar, preview, label, ghost, disabled, gutter, nth) resolved to a `CellStyle` for a given colour depth, `NO_COLOR` and `--no-bold`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Add the projects with `.claude/skills/new-project/SKILL.md` (references Snip.Fzf.Options and Snip.Fzf.Terminal, and Session where later tasks need it). Take `FzfTheme` from BL-390 and translate the part of `src/tui/tui.go` that turns a theme into attributes: the default dark256, light256, dark16 and light16 schemes chosen by terminal colour depth and background, `--no-color`, `NO_COLOR`, the bold for `fg+`/`hl+` defaults, `reverse`, and colour downgrading from RGB to 256 to 16 when the terminal supports fewer. Design for the later tasks: each section renderer owns a small input record of exactly what it draws and takes `FzfStyles`; do not build one big render-state type here (it would make every Render task touch one file, root CLAUDE.md "Parallelism").

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Theme` pin the resolved style of every element under the default scheme at 256-colour and 16-colour depth, `--color=light`, `--color=bw`, `NO_COLOR`, `--no-bold`, an RGB colour on a 16-colour terminal, and two `--color` options merged, with values measured on the pinned fzf's frame (command and date in a comment).
- [x] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` for grapheme clusters, display width from the Options part's `FzfDisplayWidth` (reference Snip.Fzf.Options; do not copy it again). Pure functions from inputs to `ScreenFrame` pieces; no console, no clock (inject a `TimeProvider` where a spinner needs one).

- 2026-12-18 (BL-362 run): delivered `Theme/` in the new `Snip.Fzf.Render.UnitLibrary` (references Options and Terminal; Session is left for the tasks that need it). `FzfStyles.From(options, env, depth)` and `FzfStyles.Resolve(FzfTheme, depth, FzfStyleSettings)` give every `tui.Col*` pair as a `CellStyle`, plus `Nth`, `NthCurrent`, `NthSelected`, `Nomatch` and `AltBackground` as `FzfColorAttribute` for the list renderer to merge by fzf's rules. `FzfThemeResolver` translates `tui.InitTheme`; `ThemeStyleConversion` translates `initPalette`'s `pair` and the light renderer's `attrCodes`; `ThemeColour` is `tui.ColorAttr` with the `BoldForce` bit. `FzfStyleSettings` carries `--no-bold`, `--black` and the layout flags (input window, header window, inline header and footer borders) that the layout task sets.
- Measured 2026-12-18 with fzf 0.76.0 (96b2a980) in WSL under `script`, 60x20, 26 lines, keys `it`, Tab, Ctrl-C, with `--multi --header --border --border-label --preview --preview-label`, replayed through `AnsiScreen`: default (xterm-256color), `TERM=xterm`, `--color=dark/light/16/bw`, `NO_COLOR=1`, `--no-color`, `--no-bold`, RGB colours under `TERM=xterm`, two merged `--color`, `--ghost`, `--disabled`. Every visible cell matched the translation. Findings: the colour depth only picks the base scheme (the light renderer's `DefaultTheme`: `dark` when `TERM` holds 256 or `tput colors` says more than 16, else `16`); fzf does not lower colours (RGB is sent as `38;2;...` under `TERM=xterm`), so the Context's "downgrading from RGB to 256 to 16" is pinned as no downgrade, as the pinned binary does (ADR-0002). `TerminalColourDepth.None` picks `16`, as fzf does below 256 colours. `--black` overrides any `bg`. Snip's option table has no `--bold` or `--black` flag (only `--no-bold`); that is outside this task.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 56f0fb79 1c293723.
- 2026-12-18: Doing -> Done. FzfStyles resolves fzf's theme into CellStyles per element for every scheme, NO_COLOR, --no-bold and RGB colours, matching fzf 0.76.0's measured frames
