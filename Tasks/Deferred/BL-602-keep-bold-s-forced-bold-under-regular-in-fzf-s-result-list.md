---
id: BL-602
title: Keep --bold's forced bold under regular in fzf's result list
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-365]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitTests/Theme]
requirement: none
created: 2026-12-22
completed:
---
# BL-602 — Keep --bold's forced bold under regular in fzf's result list

## Goal

`snip fuzzy --bold` keeps the bold on a list line whose colour attributes include `regular`, where fzf 0.76.0 keeps it.

## Context

`FzfStyleMerge.Merge` replaces the attributes under `regular`. fzf's `Attr.Merge` (`src/tui/tui.go`, MIT) keeps the forced bold (`BoldForce`) apart, but the list merges resolved `CellStyle`s, where it is plain bold. Noted as not translated by BL-365. Confirm the difference on the pinned fzf before changing anything.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests` compare a list frame drawn with `--bold` and a `regular` colour attribute with a frame measured on the pinned fzf through `AnsiScreen`.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
