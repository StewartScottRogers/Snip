---
id: BL-415
title: Describe the List folder in Snip.Fzf.Render's CLAUDE.md
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-365]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-415 — Describe the List folder in Snip.Fzf.Render's CLAUDE.md

## Goal

`Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md` has a `List` section saying what `List/` (BL-365) does.

## Context

BL-365 added `List/` (`FzfListPainter`, `FzfListSettings`, `FzfListView`, `FzfListItem`, `IFzfListRowPainter`) while BL-363 was editing the same library, so it left the project CLAUDE.md alone. Its task file Notes list what to say, including what is not translated yet (raw mode `nomatch`, full-background ANSI markers, `fg:strip`, `BoldForce`).

## Acceptance criteria

- [x] The CLAUDE.md has a `## List` section naming `FzfListPainter`, `FzfListSettings.From`, `FzfListItem.FromAnsi` and the `IFzfListRowPainter` extension point, and stays under 8,192 characters.

## Notes

- 2026-12-22: Checked against the code. Of BL-365's omissions, `nomatch`, jump labels, `marker-multi-line` padding and `--hscroll` are done since; full-background fills and `fg:strip` remain (BL-440), as does the forced bold (filed BL-602).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0e0133d0.
- 2026-12-22: Doing -> Done. Snip.Fzf.Render's CLAUDE.md describes the List folder
