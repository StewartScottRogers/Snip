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
completed: 2026-12-18
---
# BL-371 — Port fzf's query editing actions in Snip.Fzf.Actions

## Goal

The query-editing actions of fzf 0.76.0 behave as fzf's, each a file in `Editing/` over `FzfQueryEditor`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Actions: `backward-char`, `forward-char`, `backward-word`, `forward-word`, `beginning-of-line`, `end-of-line`, `backward-delete-char`, `backward-delete-char/eof`, `delete-char`, `delete-char/eof`, `backward-kill-word`, `kill-word`, `kill-line`, `unix-line-discard`, `unix-word-rubout`, `yank`, `transpose-chars`, `clear-query`, `put` and `put(STR)`, `replace-query`, `change-query(STR)`, `print-query`, the typed-character path (a printable key inserts), the `backward-eof` event when backspace empties nothing, and `search(STR)`/`clear-query` interplay with `--disabled`. A change raises the query-change event the matcher awaits.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Editing` pin each action's resulting query and cursor, that a changed query raises the change event and an unchanged one does not, and `backward-eof` on an empty query.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is covered by its group's `IFzfActionGroup` class found by reflection, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").


Delivered (2026-12-18): `Editing/` holds `FzfEditingActionGroup` (`[assembly: FzfActionGroup<...>]`), one file per action over `IFzfQueryService` (the editor, `FzfSearchInput`, the current item's text, the pressed character, `RequestQuit`, `RequestPrintQuery`, which the finder implements), and `FzfSearchInput`/`FzfSearchQuery` for `search(...)`'s override (fzf's `inputOverride`, dropped by the next edit that changes the text, tracked with `FzfQueryEditor.ChangeCount`).
Measured on fzf 0.76.0 under `script` in WSL (input apple/banana/cherry, `change` and `backward-eof` logged with `execute-silent`): Backspace, ctrl-u, ctrl-w, alt-Backspace and `backward-kill-subword` on an empty query fire `backward-eof` and no `change`; none fires with the cursor at the start of a query; `backward-delete-char/eof` and `delete-char/eof` on an empty query exit 130, and `print-query` prints the query and exits 0, each skipping the rest of the list (`print-query+change-query(zz)` prints the old query), so they return `Stop`; `delete-char` never quits; `clear-query` keeps the kill buffer; `put()` changes nothing, bare `put` types the pressed key's character (NUL for a non-character key reached through `trigger`); `replace-query` takes the shown text (`--with-nth`, no colour codes) and does nothing without a match; `change-query` to the same text raises no `change`; `search(ch)` searches even under `--disabled`, survives cursor moves and is dropped by the next text change (`search(ch)+put(a)` lists apple, `put(a)+search(ch)` lists cherry).
Also registered here, as query edits over the same editor: `backward-subword`, `forward-subword`, `kill-subword`, `backward-kill-subword`, and the spellings `line-discard` and `word-rubout` (fzf's `parseActionList`). `transpose-chars` is not an fzf 0.76.0 action, so the group has none and a test pins that; `cancel` is BL-372's; `transform-query`/`transform-search` are BL-373's.
Follow-up: BL-411 (the finder truncates the query to 1,000 runes after each round, fzf's `truncateQuery`).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8cae6f4a 0f01df1d.
- 2026-12-18: Doing -> Done. fzf's query editing actions run from Snip.Fzf.Actions' Editing group over FzfQueryEditor, measured on fzf 0.76.0
