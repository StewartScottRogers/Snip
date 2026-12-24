---
id: BL-497
title: Lay out fzf's separator for a next preview that only an action shows in Snip.Fzf.Render
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout, Original/Fzf/Snip.Fzf.Render.UnitTests/Layout, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderLook.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-497 — Lay out fzf's separator for a next preview that only an action shows in Snip.Fzf.Render

## Goal

With `--preview-window=next` and no `--preview`, but a binding that shows a preview, the separator and the least height are the ones fzf draws.

## Context

fzf 0.76.0 (`src/terminal.go`, `separatedByBorder`; MIT, ADR-0003) asks `hasPreviewer()`, which is true when a binding can show a preview even while there is no command. `FzfLayoutRules` asks `HasPreviewCommand` instead. `FzfPreviewWindowSettings.NeedsPreviewer(command, keymap)` in Snip.Fzf.Actions already answers fzf's question. The difference was read in the source, not measured.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Found by BL-380.

Closed by BL-928 without building it, by the rule of ADR-0395: only the first frame of a rare combination of options differs, and that was never measured. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The first frame of `fzf --preview-window=next --bind 'a:preview(echo x)'` on the pinned fzf is measured, and a test compares the finder's frame with it through `AnsiScreen`.
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the first frame of a rare combination of options differs, and that was never measured.
