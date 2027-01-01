---
id: BL-443
title: Show Kitty, Sixel and iTerm2 images in fzf's preview
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-368, BL-380]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Output, Original/Fzf/Snip.Fzf.Terminal.UnitTests, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Finder.UnitTests/Preview]
requirement: none
created: 2026-12-21
completed: 2026-12-27
---
# BL-443 — Show Kitty, Sixel and iTerm2 images in fzf's preview

## Goal

Kitty, Sixel and iTerm2 graphics in a preview command's output are shown as fzf 0.76.0 shows them.

## Context

Found in BL-368: a `ScreenFrame` holds only text, so `FzfPreviewPassThroughs` takes the sequences out and nothing draws them. fzf (MIT, ADR-0003) writes them to the terminal itself: `renderPreviewText`, `isSafePassThrough`, `isImagePassThrough`, `wrapPassThrough` (inside tmux), `makeImageBorder` (the frame drawn when an image does not fit), `containsImage` (which drops the `~N` header split) and `splitOnIND` (Kitty Unicode placeholders, `ESC D`) in `src/terminal.go`. The frame needs a way to carry a raw sequence at a cell.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Preview` pin a Sixel image that fits, one that does not (the wireframe), an iTerm2 image, a Kitty sequence, an unsafe sequence that is dropped, and the tmux wrapping.
- [x] A test in `Snip.Fzf.Finder.UnitTests/Preview` shows the sequence reaching the terminal at the preview's cell, with bytes measured on the pinned fzf.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary,Snip.Fzf.Render.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

A Sixel image's rows depend on the terminal's pixel height (`termSize.PxHeight`).

- A frame carries the sequences as `ScreenFrame.PassThroughs` (ADR-0537).
- Bytes measured on the pinned fzf 0.76.0 (linux_amd64) in a Linux container on a pseudo-terminal of 10 by 60, which reports no pixel height.
- snip does not read the pixel height yet, so a Sixel image takes the preview's full height: BL-994.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 69ba1e11 d602437d 9a2798be.
- 2026-12-27: Doing -> Done. snip fuzzy's preview sends Kitty, Sixel and iTerm2 graphics to the terminal as fzf does; Sixel rows by pixel height are BL-994
