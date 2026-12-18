---
id: BL-355
title: Add the finder's query editor to Snip.Fzf.Session: text buffer, cursor and word motions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-354]
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Editing, Original/Fzf/Snip.Fzf.Session.UnitTests/Editing]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-355 — Add the finder's query editor to Snip.Fzf.Session: text buffer, cursor and word motions

## Goal

`FzfQueryEditor` holds the query text and the cursor and offers every edit the query-editing actions need, with fzf's exact word and kill-ring behaviour.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate the input editing of `src/terminal.go`: insert (single character and paste), `backward-char`, `forward-char`, `backward-word`, `forward-word`, `beginning-of-line`, `end-of-line`, `backward-delete-char`, `delete-char`, `delete-char/eof`, `backward-kill-word`, `kill-word`, `kill-line`, `unix-line-discard`, `unix-word-rubout`, `yank`, `transpose-chars`, `clear-query`; fzf's word boundary (a run of non-white-space for the unix forms, alphanumeric runs for the others; `--filepath-word` makes `/` a boundary, measured on the pinned fzf), the kill buffer shared by kills and `yank`, cursor positions counted in runes with display width for wide characters, and a change counter so a caller knows whether the text changed. Measure unclear cases on the pinned fzf on a pseudo-terminal (ADR-0161). The editor is a plain class; the actions that call it live in Snip.Fzf.Actions.

## Acceptance criteria

- [x] One test per edit listed, with ASCII, wide characters, a combining mark and an empty buffer, in `Snip.Fzf.Session.UnitTests/Editing`.
- [x] Tests pin `--filepath-word` on and off for `backward-kill-word` over `a/b/c d`, and `yank` after two kills.
- [x] `dotnet build Snip.Fzf.Session.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Session.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Immutable`, `System.Text.Rune`, `System.Text.StringBuilder`; no I/O. The item and cursor rules are fzf's own behaviour, hand-built.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 466dc6c2 2f9f30b2 ecd494a0.
- 2026-12-18: Delivered `FzfQueryEditor` (+ internal `FzfWordBoundary`) in `Editing/`, translated from fzf 0.76.0's `src/terminal.go` (MIT) and measured on the pinned fzf 0.76.0 under `script` in WSL (`--query`, keys, then `|` and Enter bound to `print-query`; 68 cases). Measured: the cursor counts runes (Left between `e` and U+0301; a combining mark ends a `\pL\pN` word); fzf's `findLastMatch` takes non-overlapping matches (` aB` + backward-kill-subword leaves ` `); `unix-word-rubout` splits on ASCII white space only (U+3000 does not); the kill buffer holds one kill (`abc def`, C-w C-w C-y gives `abc `); the cursor column is the display width of the text before the cursor (`日本語`, Left: column 7 after `> `); `--filepath-word` uses `os.PathSeparator` (`/` on Unix, `\` on Windows, pinned per OS). `transpose-chars` is not an fzf 0.76.0 action (measured: `--bind ctrl-q:transpose-chars` prints `unknown action: transpose-chars`, exit 2), so the editor has none and a test pins its absence; the sub-word edits, `put`, `change-query`, `cancel` and `backward-delete-char/eof` were added for BL-369. Edits that make fzf quit or fire `backward-eof` return true when the query was empty. 124 new test cases (one skipped per OS); Session library 100% line and branch, every gate passed.
- 2026-12-18: Doing -> Done. FzfQueryEditor edits the finder's query with fzf 0.76.0's cursor, word motions, kills and yank, measured on the pinned fzf
