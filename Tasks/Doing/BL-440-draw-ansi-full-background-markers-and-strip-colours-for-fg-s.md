---
id: BL-440
title: Draw --ansi full-background markers and strip colours for fg:strip in fzf's result list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-366]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Screen, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Screen]
requirement: none
created: 2026-12-21
completed:
---
# BL-440 — Draw --ansi full-background markers and strip colours for fg:strip in fzf's result list

## Goal

`snip fuzzy --ansi` fills the rest of a line whose text sets a background and erases to the line's end, and `--color=fg:strip` drops a line's own colours, as fzf 0.76.0 does.

## Context

fzf's `--ansi` turns `ESC[K` under a background into a zero-length `FullBg` marker, which `printHighlighted` and `printItem`'s `postTask` (`src/terminal.go`) draw as a fill to the right edge (`lbg`); `ansiToColorPair` (`src/result.go`) skips colours when `ShouldStripColors` (`fg:strip`). `SgrParser` drops the erase and `FzfRowColours` has no strip. BL-365 and BL-366 left both out. Measure the frames on the pinned fzf through `AnsiScreen` before pinning them.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests` compare a frame with a full-background marker, on one line and on wrapped lines, and a frame with `--color=fg:strip` with frames measured on the pinned fzf.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary,Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f01bb75f 3923e78a.
