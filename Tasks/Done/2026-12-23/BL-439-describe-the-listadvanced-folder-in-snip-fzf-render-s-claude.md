---
id: BL-439
title: Describe the ListAdvanced folder in Snip.Fzf.Render's CLAUDE.md
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-366]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-439 — Describe the ListAdvanced folder in Snip.Fzf.Render's CLAUDE.md

## Goal

`Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md` has a `ListAdvanced` section saying what `ListAdvanced/` (BL-366) does.

## Context

BL-366 left the project CLAUDE.md alone because BL-367 was editing the library beside it. Its task file's Notes say what the section should hold.

## Acceptance criteria

- [x] The CLAUDE.md has a `## ListAdvanced` section naming `FzfAdvancedListPainter`, `FzfAdvancedListSettings.From`, `FzfAdvancedListView`, `FzfAdvancedListItem` and `FzfItemLineCounter`, and stays under 8,192 characters.

## Notes

- Checked every section against the code after BL-433, BL-434 and BL-440, together with BL-715. Also corrected: where a label that starts left of the screen lands, which section painters take a settings record, and where the separator and scroll bar options are read.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 005d9623.
- 2026-12-23: Doing -> Done. Snip.Fzf.Render's CLAUDE.md describes ListAdvanced and matches the code as it is now.
