---
id: BL-373
title: Port fzf's change-* and transform-* actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-358, BL-409]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Transform, Original/Fzf/Snip.Fzf.Actions.UnitTests/Transform]
requirement: none
created: 2026-12-18
completed:
---
# BL-373 — Port fzf's change-* and transform-* actions in Snip.Fzf.Actions

## Goal

The actions that change a setting at run time (`change-prompt`, `change-header`, ...) and their `transform-*` forms that run a command and apply its output behave as fzf's.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); the authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Each action is one file in the group's folder, found through the group's `IFzfActionGroup` class (BL-369); the group defines its own service interfaces in its folder, which the Finder implements. Actions: every `change-X(STR)` (`change-prompt`, `change-query` is A3's, `change-header`, `change-footer`, `change-ghost`, `change-pointer`, `change-nth`, `change-with-nth`, `change-multi`, `change-border-label`, `change-list-label`, `change-input-label`, `change-header-label`, `change-footer-label`, `change-preview-label`, `change-preview-window` is A6's), `transform(CMD)` (its output is an action list to run), every `transform-X(CMD)` form, `trigger(EVENT)`, `bell` and `reload`-free ones. Placeholders expand before the command runs (BL-358); a command's failing exit and empty output are handled as fzf does (measure). Each setting is an `IFzfSettingsService` property the Finder keeps.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Transform` using `ScriptedProcessRunner` pin each `change-*` result, `transform` running its output's actions in order, a `transform-*` setting its target from output, a failing command and empty output, and placeholder expansion in the command.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: no I/O in this task; child processes only through `IFzfProcessRunner` (BL-357) and `FzfPlaceholderExpander` (BL-358) where an action runs a command.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 05ce5e61 0f01df1d.
