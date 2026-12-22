---
id: BL-453
title: Record the last action run in Snip.Fzf.Actions for {fzf:action} and FZF_ACTION
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap/FzfActionDispatcherTests.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-453 — Record the last action run in Snip.Fzf.Actions for {fzf:action} and FZF_ACTION

## Goal

After each action `FzfActionDispatcher` records its name, so the finder can give `{fzf:action}` (`IFzfPlaceholderState.LastActionName`) and `FZF_ACTION` (`FzfEnvironmentState.Action`) fzf's value.

## Context

Found by BL-374. Nothing records the last action yet: both properties are only read. fzf 0.76.0 (MIT, ADR-0003) sets `t.lastAction` in `src/terminal.go` after every action of a list, except those its `processExecution` names (the `transform` and `bg-transform` family, `preview`, `change-preview`, `change-info-command`, `refresh-preview`, `execute`, `execute-silent`, `execute-multi`, `reload`, `reload-sync`, `become`); it starts as `start`. Measured (2026-12-21): `x:up+execute-silent(echo {fzf:action} $FZF_ACTION $FZF_KEY)` prints `up up x`, so it changes within a list. Take the whole `processExecution` list from the source, and measure the names of fzf's unnamed default actions (`FzfInternalActionNames`) and of the start value before pinning them.

## Acceptance criteria

- [x] Tests in `FzfActionDispatcherTests` pin the last action before any ran, within a list, after an action that is not recorded, and after an unbound character typed itself through `put`.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

Done by BL-381 in ee535ac7 (`FzfActionDispatcher.LastActionName`), which needed it. The names come from fzf's source; `start`, `char`, `down` after `toggle-down` and `position` after `pos` were measured (WSL, 2026-12-21).

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f7648135 0f01df1d.
- 2026-12-22: Doing -> Done. FzfActionDispatcher.LastActionName, delivered by BL-381 in ee535ac7; its tests and every gate of Snip.Fzf.Actions pass
