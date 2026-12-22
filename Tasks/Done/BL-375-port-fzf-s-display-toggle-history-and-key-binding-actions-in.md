---
id: BL-375
title: Port fzf's display toggle, history and key binding actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-409]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Display, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Binding, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/History, Original/Fzf/Snip.Fzf.Actions.UnitTests/Display, Original/Fzf/Snip.Fzf.Actions.UnitTests/Binding, Original/Fzf/Snip.Fzf.Actions.UnitTests/History]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-375 — Port fzf's display toggle, history and key binding actions in Snip.Fzf.Actions

## Goal

The display toggles, the history actions and the `rebind`/`unbind`/`toggle-bind` actions behave as fzf's.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); the authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Each action is one file in the group's folder, found through the group's `IFzfActionGroup` class (BL-369); the group defines its own service interfaces in its folder, which the Finder implements. Actions: `toggle-wrap`, `toggle-multi-line`, `toggle-hscroll`, `toggle-header`, `toggle-header-first`, `show-header`, `hide-header`, `show-footer`, `hide-footer`, `toggle-footer`, `toggle-raw`, `toggle-ignore-case`, `toggle-sort` if not A4's, `change-border`-style toggles, `clear-screen`, `redraw`, `refresh`, `bell`, `previous-history`, `next-history`, `prev-history` (the finder's history is BL-379: define `IFzfHistoryService` here), `rebind(KEYS)`, `unbind(KEYS)`, `toggle-bind(KEYS)` over `FzfKeymap`, plus every remaining action in the options table not assigned to A2 to A6 or A8 (list the leftovers in the task log and assign each to a file here).

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Display`, `/History` and `/Binding` pin each toggle's setting before and after, history stepping at both ends with and without a typed query, and rebind/unbind/toggle-bind changing dispatch.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: no I/O in this task; child processes only through `IFzfProcessRunner` (BL-357) and `FzfPlaceholderExpander` (BL-358) where an action runs a command.

Leftovers of the options table that no task had named, and where each went:
- `Display/`: `toggle-wrap-word`, `enable-raw`, `disable-raw`, `toggle-zoom`, `print`; also `bell`, which BL-373 named too (agreed with that lane, which registers `bg-cancel`).
- BL-374 (noted there): `execute-multi`, `toggle-preview-wrap-word`. They share that group's command requests and preview state, so they are not assigned to a file here.
- BL-429: `wait`, which holds back the rest of its list and so belongs in `FzfActionDispatcher`.
- BL-428: `sigstop`, the internal action behind `ctrl-z`; not an options-table name.

Not actions of fzf 0.76.0 (measured: `unknown action`, exit 2; a test pins that none is registered): `toggle-header-first`, `show-footer`, `hide-footer`, `toggle-footer`, `toggle-ignore-case`, `change-border`, `redraw`, `refresh`. `toggle-sort` is in `Selection/` (BL-372).

Services for the finder: `IFzfDisplaySettings`, `IFzfScreen`, `IFzfPrintQueue`, `IFzfRawSwitch` (BL-378, BL-382) and `IFzfHistoryService` (BL-379).

## Log

- 2026-12-18: Created.

- Coordinator: BL-371 already registered `backward-subword`, `forward-subword`, `kill-subword`, `backward-kill-subword`, `line-discard` and `word-rubout` in `Editing/`. Do not register them again: the registry throws on a duplicate name.
- 2026-12-21: Backlog -> Doing. Criteria at claim: e96cdee3 0f01df1d.
- 2026-12-21: Doing -> Done. fzf's wrap, multi-line, hscroll, header, raw, zoom, bell, clear-screen, print, history and unbind/rebind/toggle-bind actions run as measured on fzf 0.76.0
