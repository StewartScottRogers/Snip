---
id: BL-374
title: Port fzf's execute, become, reload and preview actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-358, BL-361]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Commands, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Actions.UnitTests/Commands, Original/Fzf/Snip.Fzf.Actions.UnitTests/Preview, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/PreviewWindow/FzfPreviewWindowSpec.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/PreviewWindowTypedTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-374 — Port fzf's execute, become, reload and preview actions in Snip.Fzf.Actions

## Goal

`execute`, `execute-silent`, `become`, `reload`, `reload-sync` and the preview actions behave as fzf's: they ask the Finder to run a command or change the preview window through typed requests.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); the authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Each action is one file in the group's folder, found through the group's `IFzfActionGroup` class (BL-369); the group defines its own service interfaces in its folder, which the Finder implements. Actions: `execute(CMD)` (also the `execute:CMD` and delimiter forms the option checks accept), `execute-silent`, `become`, `reload`, `reload-sync`, `preview(CMD)`, `change-preview`, `change-preview-window`, `toggle-preview`, `show-preview`, `hide-preview`, `refresh-preview`, `preview-up`, `preview-down`, `preview-page-up`, `preview-page-down`, `preview-half-page-up`, `preview-half-page-down`, `preview-top`, `preview-bottom`, `toggle-preview-wrap`, `toggle-preview-follow`, `toggle-preview-cycle`. The commands run in the Finder (suspend and resume, BL-381); here each action expands placeholders (`FzfPlaceholderExpander`) and builds a typed request (`RunExecute`, `RunBecome`, `Reload`, `SetPreview`, ...). `reload` hands the command to the source (BL-361). `become` carries the exit-code rule of ADR-0161. Not network: `--listen` actions are out of scope.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Commands` and `/Preview` pin the typed request each action produces (command text after expansion, silent or not, sync or not), preview scroll offsets and toggles from a scripted preview state, and `toggle-preview` with a hidden-by-default preview.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: no I/O in this task; child processes only through `IFzfProcessRunner` (BL-357) and `FzfPlaceholderExpander` (BL-358) where an action runs a command.

Also port the two options-table actions the Context does not name (found by BL-375, which left them because these folders own the command requests and the preview state): `execute-multi(CMD)`, fzf's `executeCommand` with every placeholder forced to its `+` form, and `toggle-preview-wrap-word`, which flips word wrapping and sets wrapping to match, while `toggle-preview-wrap` turned off also ends word wrapping (`src/terminal.go`, `actTogglePreviewWrap`).

Done here (2026-12-21):

- `touches` widened by the project's CLAUDE.md and by `FzfPreviewWindowSpec` and its tests: `change-preview-window` needs the layout parser, which was internal, so the record gained `Apply` and `DefaultBorderFrom`. No task in Doing touched them.
- `execute-multi` and `toggle-preview-wrap-word` are included, measured: with `a 1` and `b 2` marked, `execute-multi(echo {})` got both lines; `toggle-preview-wrap-word` after `toggle-preview-wrap` wraps by word, and once more stops wrapping.
- `toggle-preview-follow` and `toggle-preview-cycle`, which the Context names, do not exist in fzf 0.76.0 (`unknown action`, exit 2), nor in `FzfBindingChecks`, so neither is registered. `change-preview-window(follow)` and `(cycle)` do those jobs.
- Standard error, measured: `execute` and `execute-multi` write it to fzf's own, or to the terminal when that is redirected; `execute-silent` and `reload` to the null device; `become` to fzf's own; the preview shows it with standard output. The project's CLAUDE.md has the full table.
- `FzfPreviewWindow` holds the preview rules, so the finder only lays out, draws and runs commands. It is also the `IFzfMousePreview` that BL-376 asks for; that part is translated from `actMouse` and unit tested, not measured. Kept different: scrolling with `cycle` when every line is a header line makes fzf panic (integer divide by zero); snip stays put.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: e5fb5f14 0f01df1d.
- 2026-12-21: Doing -> Done. Command and preview actions ported and measured on fzf 0.76.0; fast suite and quality gates pass
