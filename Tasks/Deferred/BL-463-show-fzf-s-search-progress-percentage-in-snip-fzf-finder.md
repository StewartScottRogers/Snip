---
id: BL-463
title: Show fzf's search progress percentage in Snip.Fzf.Finder
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-378]
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Matching, Original/Fzf/Snip.Fzf.Session.UnitTests/Matching, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-21
completed:
---
# BL-463 — Show fzf's search progress percentage in Snip.Fzf.Finder

## Goal

A search that takes longer than 200 ms shows its progress in the counter, such as `12/100000 (40%)`, as fzf 0.76.0 does.

## Context

fzf's matcher (`src/matcher.go`, MIT) reports progress once a scan has run for 200 ms (`progressMinDuration`), and `UpdateProgress` in `src/terminal.go` redraws the info line when the whole percentage changes. `FzfMatcher` publishes no progress event, so `Snip.Fzf.Finder` cannot show one; `FzfInfoView` already draws a percentage.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Session.UnitTests/Matching` pin when progress is published, with a manual scheduler and clock, and a test in `Snip.Fzf.Finder.UnitTests/Loop` pins the counter's text.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-378.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
