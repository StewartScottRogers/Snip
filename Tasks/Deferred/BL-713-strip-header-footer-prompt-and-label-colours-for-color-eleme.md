---
id: BL-713
title: Strip header, footer, prompt and label colours for --color=ELEMENT:strip in snip fuzzy
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-440]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfSectionText.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfHeaderPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfFooterPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfInputPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfLabelText.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme/FzfStyles.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme/FzfColourStripping.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/Sections]
requirement: none
created: 2026-12-23
completed:
---
# BL-713 — Strip header, footer, prompt and label colours for --color=ELEMENT:strip in snip fuzzy

## Goal

Under `--color=header:strip` (and `footer`, `prompt`, `border-label` and the other label elements) `snip fuzzy` draws that text without its own colour codes, as fzf 0.76.0 does.

## Context

fzf draws headers, footers, the prompt and labels through the same `colorOffsets` as results, so `strip` on their element drops their colours (`ansiToColorPair`, `src/result.go`). Measured on the pinned fzf on a 10 by 40 pseudo-terminal: with `--ansi --header-lines=1 --color=header:strip,prompt:strip,label:strip`, a red header line, a green `--prompt` and a magenta `--border-label` all show in the theme's colours; `snip fuzzy` keeps their own. BL-440 did this for the result list: `FzfStyles.Stripping` says which text is stripped and `FzfRowPalette.Stripped` holds what replaces the colours. `FzfSectionText` makes the palette the sections draw with.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests` compare a header, a footer, a prompt and a border label with colour codes under `strip` with frames measured on the pinned fzf.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
