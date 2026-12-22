---
id: BL-373
title: Port fzf's change-* and transform-* actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-358, BL-409]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Transform, Original/Fzf/Snip.Fzf.Actions.UnitTests/Transform, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfBindingChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Binding/FzfActionList.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/ActionListTypedTests.cs, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Snip.Fzf.Process.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection/FzfSelection.cs, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection/FzfSelection.Marks.cs, Original/Fzf/Snip.Fzf.Session.UnitTests/Selection/FzfSelectionTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-373 — Port fzf's change-* and transform-* actions in Snip.Fzf.Actions

## Goal

The actions that change a setting at run time (`change-prompt`, `change-header`, ...) and their `transform-*` forms that run a command and apply its output behave as fzf's.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); the authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Each action is one file in the group's folder, found through the group's `IFzfActionGroup` class (BL-369); the group defines its own service interfaces in its folder, which the Finder implements. Actions: every `change-X(STR)` (`change-prompt`, `change-query` is A3's, `change-header`, `change-footer`, `change-ghost`, `change-pointer`, `change-nth`, `change-with-nth`, `change-multi`, `change-border-label`, `change-list-label`, `change-input-label`, `change-header-label`, `change-footer-label`, `change-preview-label`, `change-preview-window` is A6's), `transform(CMD)` (its output is an action list to run), every `transform-X(CMD)` form, `trigger(EVENT)`, `bell` and `reload`-free ones. Placeholders expand before the command runs (BL-358); a command's failing exit and empty output are handled as fzf does (measure). Each setting is an `IFzfSettingsService` property the Finder keeps.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Transform` using `ScriptedProcessRunner` pin each `change-*` result, `transform` running its output's actions in order, a `transform-*` setting its target from output, a failing command and empty output, and placeholder expansion in the command.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: no I/O in this task; child processes only through `IFzfProcessRunner` (BL-357) and `FzfPlaceholderExpander` (BL-358) where an action runs a command.

`touches` widened (no task in Doing held these files): `FzfActionList.TryParse` in Snip.Fzf.Options, because its action list parser is internal and `transform` runs its output through it; `FzfSelection.ChangeMulti` in Snip.Fzf.Session, because the `-m` limit was fixed at construction; and one `InternalsVisibleTo` line in Snip.Fzf.Process, so `change-nth` uses its translation of `ParseRange`.

Delivered: `Transform/FzfTransformActionGroup` registers 15 `change-*`, 17 `transform-*` and 17 `bg-transform-*` actions, `transform`, `bg-transform`, `bg-cancel`, `change-multi` and `trigger`. One class per kind of setting, so the plain text settings are one table line each, not one file each. `bell` is BL-375's, by agreement between the lanes, since the registry refuses a name twice; `change-query` and `search` are BL-371's; `wait` is left to BL-375's list of leftovers.

For the finder (BL-378, BL-382): provide `IFzfSettingsService`, `IFzfChildEnvironmentSource`, `FzfBackgroundTransforms`, `IFzfProcessRunner`, `FzfShell`, `FzfPlaceholderExpander` and `IFzfPlaceholderState` in the context; call `StartQueued` after every round, `ApplyAsync` for each `Finished` entry, and `Cancel` on exit.

Measured on fzf 0.76.0 (WSL, tmux, 2026-12-21): a transform's exit code is ignored and empty output empties the setting; `transform-prompt` takes the first line, `transform-header` all; output that is not an action list is ignored whole; a bare `put` in the output works only from a printable key, and in a `bg-transform` types the key that ran it; `change-nth(1|2|zz||1..)` from `--nth 2` gives `..`, `1`, `2`, `..`; `change-with-nth` does nothing without `--with-nth`; six presses of a slow `bg-transform-prompt` run three, then only the newest waiting one.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 05ce5e61 0f01df1d.
- 2026-12-21: Doing -> Done. fzf's change-*, transform-*, bg-transform-*, bg-cancel, change-multi and trigger actions run from Snip.Fzf.Actions' Transform group
