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
completed: 2026-12-24
---
# BL-713 — Strip header, footer, prompt and label colours for --color=ELEMENT:strip in snip fuzzy

## Goal

Under `--color=header:strip` (and `footer`, `prompt`, `border-label` and the other label elements) `snip fuzzy` draws that text without its own colour codes, as fzf 0.76.0 does.

## Context

fzf draws headers, footers, the prompt and labels through the same `colorOffsets` as results, so `strip` on their element drops their colours (`ansiToColorPair`, `src/result.go`). Measured on the pinned fzf on a 10 by 40 pseudo-terminal: with `--ansi --header-lines=1 --color=header:strip,prompt:strip,label:strip`, a red header line, a green `--prompt` and a magenta `--border-label` all show in the theme's colours; `snip fuzzy` keeps their own. BL-440 did this for the result list: `FzfStyles.Stripping` says which text is stripped and `FzfRowPalette.Stripped` holds what replaces the colours. `FzfSectionText` makes the palette the sections draw with.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the colours of a header, prompt or label under :strip differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests in `Snip.Fzf.Render.UnitTests` compare a header, a footer, a prompt and a border label with colour codes under `strip` with frames measured on the pinned fzf.
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the colours of a header, prompt or label under :strip differ.
