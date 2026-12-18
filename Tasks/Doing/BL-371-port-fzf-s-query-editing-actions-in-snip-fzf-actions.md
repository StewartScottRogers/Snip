---
id: BL-371
title: Port fzf's query editing actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-355]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Editing, Original/Fzf/Snip.Fzf.Actions.UnitTests/Editing]
requirement: none
created: 2026-12-18
completed:
---
# BL-371 — Port fzf's query editing actions in Snip.Fzf.Actions

## Goal

The query-editing actions of fzf 0.76.0 behave as fzf's, each a file in `Editing/` over `FzfQueryEditor`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Actions: `backward-char`, `forward-char`, `backward-word`, `forward-word`, `beginning-of-line`, `end-of-line`, `backward-delete-char`, `backward-delete-char/eof`, `delete-char`, `delete-char/eof`, `backward-kill-word`, `kill-word`, `kill-line`, `unix-line-discard`, `unix-word-rubout`, `yank`, `transpose-chars`, `clear-query`, `put` and `put(STR)`, `replace-query`, `change-query(STR)`, `print-query`, the typed-character path (a printable key inserts), the `backward-eof` event when backspace empties nothing, and `search(STR)`/`clear-query` interplay with `--disabled`. A change raises the query-change event the matcher awaits.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Editing` pin each action's resulting query and cursor, that a changed query raises the change event and an unchanged one does not, and `backward-eof` on an empty query.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is covered by its group's `IFzfActionGroup` class found by reflection, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8cae6f4a 0f01df1d.
