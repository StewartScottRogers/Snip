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
completed:
---
# BL-415 — Describe the List folder in Snip.Fzf.Render's CLAUDE.md

## Goal

`Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md` has a `List` section saying what `List/` (BL-365) does.

## Context

BL-365 added `List/` (`FzfListPainter`, `FzfListSettings`, `FzfListView`, `FzfListItem`, `IFzfListRowPainter`) while BL-363 was editing the same library, so it left the project CLAUDE.md alone. Its task file Notes list what to say, including what is not translated yet (raw mode `nomatch`, full-background ANSI markers, `fg:strip`, `BoldForce`).

## Acceptance criteria

- [ ] The CLAUDE.md has a `## List` section naming `FzfListPainter`, `FzfListSettings.From`, `FzfListItem.FromAnsi` and the `IFzfListRowPainter` extension point, and stays under 8,192 characters.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0e0133d0.
