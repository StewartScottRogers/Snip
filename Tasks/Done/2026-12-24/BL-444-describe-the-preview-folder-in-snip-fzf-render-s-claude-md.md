---
id: BL-444
title: Describe the Preview folder in Snip.Fzf.Render's CLAUDE.md
priority: Low
assignee: Claude
pipeline: docs
depends-on: [BL-368]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-21
completed: 2026-12-24
---
# BL-444 — Describe the Preview folder in Snip.Fzf.Render's CLAUDE.md

## Goal

`Snip.Fzf.Render.UnitLibrary/CLAUDE.md` tells the next lane what the `Preview/` folder gives and the rules it keeps.

## Context

BL-368 stayed in its own folders because other lanes were working in the library. BL-415 does the same for `List/`. Say: `FzfPreviewPainter.Paint` draws the border, label, `~N` header, lines, scrollbar and spinner, position or `Loading ..`, and returns whether the preview is scrollable; `FzfPreviewScrolling` gives the offsets; lines go in as the command wrote them; `FzfPreviewView.IsUnchanged` matters because fzf, redrawing the same output, takes several lines for scrollable even when they fit; `FzfAnsiSgr` and `FzfAnsiEscapes` (in `Snip.Fzf.Terminal/Ansi` since BL-594) translate `src/ansi.go`, from which `SgrParser` differs; images, links and underline styles are not drawn (BL-442, BL-443).

## Acceptance criteria

- [x] BL-870 holds this task's work and criteria.

## Notes

Merged into BL-870 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- `Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md` has a `## Preview` section that states each point above as the code has it, and the file is at most 8,192 characters.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: c446e236.
- 2026-12-24: Doing -> Done. Not built: merged into BL-870 (ADR-0395, BL-928).
