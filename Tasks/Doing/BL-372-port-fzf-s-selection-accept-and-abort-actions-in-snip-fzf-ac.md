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
completed:
---
# BL-372 — Port fzf's selection, accept and abort actions in Snip.Fzf.Actions

## Goal

The selection, accept and abort actions of fzf 0.76.0 behave as fzf's: they end the finder with the right exit request and selection, or change the marks.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Actions: `accept`, `accept-non-empty`, `accept-or-print-query`, `abort`, `cancel`, `close`, `ignore`, `select`, `deselect`, `toggle`, `toggle-in`, `toggle-out`, `toggle-all`, `select-all`, `deselect-all`, `clear-selection`, `toggle+down` style chains, `exclude` and `exclude-multi`, `toggle-sort`, `toggle-track`, `toggle-track-current`, `enable-search`, `disable-search`, `toggle-search`, `toggle-input`, `hide-input`, `show-input`. The accept and abort actions produce a typed `FzfExitRequest` (accepted with the items to print, exit code 0; aborted, 130; no match, 1; the Finder, BL-378, maps it to the exit and printing). `--multi` limits (`-m N` stops marking at N: fzf's message, measured), `--select-1`, `--exit-0` and `--print-query`/`--expect` output belong to the Finder.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Selection` pin each action's marks, cursor and exit request, `accept` on an empty list, `accept-non-empty`, `accept-or-print-query`, toggle past the `-m` limit, and `close` closing the preview first and aborting second.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is covered by its group's `IFzfActionGroup` class found by reflection, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: d0420c9d 0f01df1d.
