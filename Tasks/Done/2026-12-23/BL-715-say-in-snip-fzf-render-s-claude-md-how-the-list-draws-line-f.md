---
id: BL-715
title: Say in Snip.Fzf.Render's CLAUDE.md how the list draws line fills and stripped colours
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-433, BL-440]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-715 — Say in Snip.Fzf.Render's CLAUDE.md how the list draws line fills and stripped colours

## Goal

The List section of `Snip.Fzf.Render`'s `CLAUDE.md` describes line fills and `strip` as BL-440 built them.

## Context

The file says "Not drawn: `--ansi` full-background fills and `fg:strip` (BL-440)", which is no longer true. BL-440 could not change it while BL-433 held the file. True now: `FzfAnsiTextReader` reads `--ansi` text as fzf's `extractColor` does, `FzfListItem.LineFills` holds what `ESC[K` fills a line with, by the index after the line's end, `FzfStyles.Stripping` says which list text drops its own colours, and `FzfRowPalette.Stripped` holds what replaces them.

## Acceptance criteria

- [x] `Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md` no longer says fills and `fg:strip` are not drawn, and names the four types above.
- [x] The file is at most 8,192 characters.

## Notes

- Delivered with BL-439, which changes the same file.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8c597541 14ed40aa.
- 2026-12-23: Doing -> Done. Snip.Fzf.Render's CLAUDE.md says how the list draws line fills and stripped colours.
