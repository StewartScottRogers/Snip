---
id: BL-437
title: Correct three mouse doc comments in Snip.Fzf.Terminal and Snip.Fzf.Actions
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model/FzfMouseButton.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model/FzfMouseEvent.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfInternalActionNames.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-24
---
# BL-437 — Correct three mouse doc comments in Snip.Fzf.Terminal and Snip.Fzf.Actions

## Goal

Three doc comments say what fzf 0.76.0 and Snip's mouse handling do.

## Context

Found while porting the mouse (BL-376), where these files were outside the task:

- `FzfMouseButton.Middle` says fzf ignores the middle button. Measured on fzf 0.76.0 (2026-12-21): a middle click on an item runs the `right-click` binding (with `-m` it toggles the item).
- `FzfMouseEvent.IsDoubleClick` says it is true for the second press. The input decoder always leaves it false, and `FzfMouseHandler` (`Snip.Fzf.Actions/Mouse`) times double clicks itself and does not read it; fzf's double click ends on the release.
- `FzfInternalActionNames.Click` says the action moves the cursor. The handler moves the cursor before it dispatches any click; the action itself does nothing, as fzf's `actClick`.

Comments only: no behaviour changes, and the `IsDoubleClick` parameter stays.

## Acceptance criteria

- [x] BL-870 holds this task's work and criteria.

## Notes

Merged into BL-870 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- The three doc comments named in the Context state the behaviour given there.
- `dotnet build` is clean and `git diff` shows only comment lines changed in `.cs` files.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: c446e236.
- 2026-12-24: Doing -> Done. Not built: merged into BL-870 (ADR-0395, BL-928).
