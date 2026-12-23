---
id: BL-440
title: Draw --ansi full-background markers and strip colours for fg:strip in fzf's result list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-366]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme/FzfStyles.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme/FzfColourStripping.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview/FzfPreviewSgr.cs, Documentation/Product/Upstreams/Fzf.md, Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Screen, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Screen]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-440 — Draw --ansi full-background markers and strip colours for fg:strip in fzf's result list

## Goal

`snip fuzzy --ansi` fills the rest of a line whose text sets a background and erases to the line's end, and `--color=fg:strip` drops a line's own colours, as fzf 0.76.0 does.

## Context

fzf's `--ansi` turns `ESC[K` under a background into a zero-length `FullBg` marker, which `printHighlighted` and `printItem`'s `postTask` (`src/terminal.go`) draw as a fill to the right edge (`lbg`); `ansiToColorPair` (`src/result.go`) skips colours when `ShouldStripColors` (`fg:strip`). `SgrParser` drops the erase and `FzfRowColours` has no strip. BL-365 and BL-366 left both out. Measure the frames on the pinned fzf through `AnsiScreen` before pinning them.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests` compare a frame with a full-background marker, on one line and on wrapped lines, and a frame with `--color=fg:strip` with frames measured on the pinned fzf.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary,Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

- fzf reads `--ansi` text with its own parser (`extractColor`), which differs from a terminal: a line feed is never coloured, the last colour is lost when a code that changes nothing ends the text, and `ESC[K` also marks the end of the text. `FzfAnsiTextReader` follows it with the parser the preview already had, in place of `SgrParser`.
- `touches` widened: `strip` has to come out of the theme (`Theme/FzfStyles.cs`, `FzfColourStripping.cs`); `Preview/FzfPreviewSgr.cs` took time in the square of a sequence's parameters; two documents named what changed.
- Wrapping a result cut off at the top, and dimming line breaks, also took time in the square of the text's length and are now linear.
- Measured on 38 screens of 10 by 40 on the pinned fzf; `snip fuzzy` drew the same whole screen for all but the header, prompt and label (BL-713).
- `Snip.Fzf.Render`'s `CLAUDE.md` was held by BL-433; BL-715 corrects it.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f01bb75f 3923e78a.
- 2026-12-23: Doing -> Done. Line fills and strip match the pinned fzf's screens; every quality gate passes for both libraries. Follow-ups: BL-713, BL-714, BL-715.
