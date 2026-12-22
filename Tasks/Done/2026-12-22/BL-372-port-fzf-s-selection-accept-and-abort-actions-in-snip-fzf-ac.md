---
id: BL-372
title: Port fzf's selection, accept and abort actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-356]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Selection, Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-372 — Port fzf's selection, accept and abort actions in Snip.Fzf.Actions

## Goal

The selection, accept and abort actions of fzf 0.76.0 behave as fzf's: they end the finder with the right exit request and selection, or change the marks.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Actions: `accept`, `accept-non-empty`, `accept-or-print-query`, `abort`, `cancel`, `close`, `ignore`, `select`, `deselect`, `toggle`, `toggle-in`, `toggle-out`, `toggle-all`, `select-all`, `deselect-all`, `clear-selection`, `toggle+down` style chains, `exclude` and `exclude-multi`, `toggle-sort`, `toggle-track`, `toggle-track-current`, `enable-search`, `disable-search`, `toggle-search`, `toggle-input`, `hide-input`, `show-input`. The accept and abort actions produce a typed `FzfExitRequest` (accepted with the items to print, exit code 0; aborted, 130; no match, 1; the Finder, BL-378, maps it to the exit and printing). `--multi` limits (`-m N` stops marking at N: fzf's message, measured), `--select-1`, `--exit-0` and `--print-query`/`--expect` output belong to the Finder.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Selection` pin each action's marks, cursor and exit request, `accept` on an empty list, `accept-non-empty`, `accept-or-print-query`, toggle past the `-m` limit, and `close` closing the preview first and aborting second.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is covered by its group's `IFzfActionGroup` class found by reflection, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").

Delivered (2026-12-18): `Selection/SelectionActionGroup` registers 35 actions, one file each: `accept`, `accept-non-empty`, `accept-or-print-query`, `abort`, `cancel`, `close`, `ignore`, `select`, `deselect`, `toggle`, `multi-toggle-down`/`multi-toggle-up` (tab and shift-tab defaults), `toggle-down`/`toggle-up` (toggle then the movement group's `down`/`up`, through the dispatcher), `toggle-in`/`toggle-out` (by `--layout`), `select-all`, `deselect-all`, `toggle-all`, `clear-selection` and `clear-multi`, `exclude`, `exclude-multi`, `toggle-sort`, `enable-search`, `disable-search`, `toggle-search`, `toggle-input`, `hide-input`, `show-input`, `toggle-track`, `toggle-track-current`, `track-current` and `track`, `untrack-current`. The accept and abort actions hand an `FzfExitRequest` (kind, query, items, `--expect` key; exit code 0, 1 or 130; `LinesBeforeItems(printQuery, expectsKeys)` gives fzf's query-then-key order) to `IFzfExitRequests` and stop the list. Services the finder provides, defined in `Selection/`: `IFzfExitRequests`, `IFzfSearchSwitches`, `IFzfInputSwitch`, `IFzfPreviewWindowSwitch`, `IFzfItemExclusion`, `IFzfSourceProgress`, `IFzfListLayout`; the actions also use `FzfSelection` and `FzfQueryEditor` from the context.

Measured with fzf 0.76.0 under `script` in WSL (keys 0.4 s apart; a burst of keys accepts the stale list): Enter on no match exits 1 printing nothing (`--print-query`: the query; `--expect`: the key line); `--expect=ctrl-x` and Enter prints an empty line first; `accept-or-print-query` on no match prints the query alone, exit 0, even with `--expect` and `--print-query`; marks hidden by the query are still accepted; `accept+up` and `abort+accept` stop after the first; `cancel` clears into the kill buffer, aborts on an empty query; `close` hides the preview first, then exits 130; tab in the default layout cannot move down from the first entry; `-m2` stops the third mark with no message (info line `3/3 (2/2)`); `exclude` three times then Enter exits 1; `toggle-sort` lists `ab` before `b` for `b`. Left to the dispatcher (filed as BL-416): fzf's track-blocked gating (abort and cancel unblock instead of exiting) and the query restore while the input is hidden.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: d0420c9d 0f01df1d.
- 2026-12-18: Doing -> Done. fzf's selection, accept and abort actions run from Snip.Fzf.Actions' Selection group, accept and abort ending with a measured FzfExitRequest
