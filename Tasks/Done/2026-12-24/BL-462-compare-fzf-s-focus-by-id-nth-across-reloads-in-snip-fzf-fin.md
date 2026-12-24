---
id: BL-462
title: Compare fzf's focus by id-nth across reloads in Snip.Fzf.Finder
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-381]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection, Original/Fzf/Snip.Fzf.Session.UnitTests/Selection]
requirement: none
created: 2026-12-21
completed: 2026-12-24
---
# BL-462 — Compare fzf's focus by id-nth across reloads in Snip.Fzf.Finder

## Goal

After a reload with `--id-nth`, the `focus` event is raised only when the cursor is on an item with another key, as fzf 0.76.0 does.

## Context

`FzfFinderRounds.IsFocusMoved` compares item index and major revision, so any item focused after a reload counts as new. fzf's `updateFocus` (`src/terminal.go`, MIT) compares the `--id-nth` keys when the major revision differs. `FzfSelection` builds that key privately (`KeyOf`), so it has to offer it. Reload itself is BL-381's. Read from fzf's source: measure before pinning.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Found by BL-378.

Closed by BL-928 without building it, by the rule of ADR-0395: only a binding on focus together with --id-nth and a reload shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin that a reload to an item with the same key raises no `focus`, that another key does, and that without `--id-nth` it always does, measured on the pinned fzf 0.76.0 (command and date in a comment).
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary,Snip.Fzf.Session.UnitLibrary` passes every gate.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a binding on focus together with --id-nth and a reload shows it.
