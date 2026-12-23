---
id: BL-612
title: Raise no change after a jump event's actions in snip fuzzy, as fzf
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderRounds.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-22
completed:
---
# BL-612 — Raise no change after a jump event's actions in snip fuzzy, as fzf

## Goal

A query that a `jump` or `jump-cancel` binding changes raises no `change` event, as in fzf 0.76.0.

## Context

Found by BL-413. fzf is MIT (ADR-0003). In its `Loop` (`src/terminal.go`, v0.76.0) a key pressed in jump mode runs the `jump` or `jump-cancel` actions in a branch that neither cuts nor compares the query, so `change` is not raised, then or later. Measured on the pinned fzf 0.76.0 (Linux, `script`, 2026-12-22, input `cherry`, `apple`): `--print-query --disabled --bind "ctrl-o:jump,jump:put(x)+print(j),change:print(changed)"`, then Ctrl-O, `a`, Enter prints `x`, `j` and `cherry`, without `changed`.

`FzfFinderRounds.LandAsync` raises both events through `RaiseAsync`, whose dispatcher round raises `change`. Whether fzf searches for the new query at once was not measured (its source sets `changed` only outside this branch): measure it without `--disabled` first.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin the measurement above, and what the list shows after `jump:put(...)` with searching on, measured on the pinned fzf 0.76.0.
- [ ] `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
